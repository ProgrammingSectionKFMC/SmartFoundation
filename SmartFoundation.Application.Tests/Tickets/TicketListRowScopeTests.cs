using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using SmartFoundation.Application.Services;
using SmartFoundation.DataEngine.Core.Interfaces;
using SmartFoundation.DataEngine.Core.Models;
using SmartFoundation.Mvc.Controllers;
using SmartFoundation.Mvc.Controllers.Tickets;
using SmartFoundation.Mvc.Services.DataLoad;
using SmartFoundation.UI.ViewModels.SmartPage;
using SmartFoundation.UI.ViewModels.SmartTable;
using Row = System.Collections.Generic.Dictionary<string, object?>;

namespace SmartFoundation.Application.Tests.Tickets;

/// <summary>
/// Runs the TicketList action against fake Masters_DataLoad result sets and checks the page model.
/// </summary>
public class TicketListRowScopeTests
{
    private const string UserId = "50";

    private static readonly string[] RowScopeFields =
    {
        "isAssignedToMe", "isInMyUnit", "isClarificationForMyUnit",
        "requiresQualityReview", "allowsChildTickets"
    };

    public static IEnumerable<object[]> RowScopeFieldData => RowScopeFields.Select(f => new object[] { f });

    [Theory]
    [MemberData(nameof(RowScopeFieldData))]
    public async Task RowScopeField_ReachesTheRow_AsBoolean(string field)
    {
        var table = await LoadTableAsync();

        table.Rows.Select(r => r[field]).Should().Equal(true, false);
    }

    [Theory]
    [MemberData(nameof(RowScopeFieldData))]
    public async Task RowScopeField_IsNotShownAsAColumn(string field)
    {
        var table = await LoadTableAsync();

        table.Columns.Select(c => c.Field).Should().Contain("ticketNo").And.NotContain(field);
    }

    [Fact]
    public async Task Page_StillLoads_WhenTheDatabaseDoesNotReturnTheScopeFields()
    {
        var table = await LoadTableAsync(withScopeFields: false);

        table.Rows.Should().HaveCount(2);
        table.Rows[0].Should().NotContainKey("isInMyUnit");
    }

    [Fact]
    public async Task Page_RedirectsHome_WhenUserHasNoPermissions()
    {
        var result = await LoadPageAsync(withScopeFields: true);

        result.Should().BeOfType<RedirectToActionResult>().Which.ControllerName.Should().Be("Home");
    }

    private static async Task<SmartTableDsModel> LoadTableAsync(bool withScopeFields = true)
    {
        var result = await LoadPageAsync(withScopeFields, "SELECT");
        var page = result.Should().BeOfType<ViewResult>().Which.Model.Should().BeOfType<SmartPageViewModel>().Subject;
        return page.TableDS!;
    }

    private static async Task<IActionResult> LoadPageAsync(bool withScopeFields, params string[] permissions)
    {
        var engine = new Mock<ISmartComponentService>();
        engine.Setup(e => e.ExecuteAsync(It.IsAny<SmartRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(PageData(withScopeFields, permissions));

        var masters = new MastersServies(engine.Object, NullLogger<MastersServies>.Instance);
        var http = new DefaultHttpContext { Session = new TestSession() };
        http.Session.SetString("usersID", UserId);
        http.Session.SetString("IdaraID", "1");

        var controller = new TicketController(masters, new CrudController(masters), Mock.Of<IWebHostEnvironment>())
        {
            ControllerContext = new ControllerContext { HttpContext = http },
            TempData = new TempDataDictionary(http, Mock.Of<ITempDataProvider>())
        };

        return await controller.TicketList(
            new RequestScopedDataLoadService(masters, new HttpContextAccessor { HttpContext = http }));
    }

    // Result sets in the order documented in Tickets.TicketListDL, after the permissions table.
    private static SmartResponse PageData(bool withScopeFields, string[] permissions)
    {
        var scopeFields = withScopeFields ? RowScopeFields : Array.Empty<string>();
        var tables = new (string[] Columns, Row[] Rows)[]
        {
            (new[] { "permissionTypeName_E" }, permissions.Select(p => new Row { ["permissionTypeName_E"] = p }).ToArray()),
            (new[] { "ticketID", "ticketNo", "ticketStatusCode", "assignedUserID_FK" }.Concat(scopeFields).ToArray(), new[]
            {
                Ticket(1, scopeFields, true),
                Ticket(2, scopeFields, false)
            }),
            (new[] { "ticketStatusID" }, Array.Empty<Row>()),
            (new[] { "serviceID", "serviceName_A", "ticketClassID_FK" }, Array.Empty<Row>()),
            (new[] { "pauseReasonID", "pauseReasonName_A" }, Array.Empty<Row>()),
            (new[] { "arbitrationReasonID", "arbitrationReasonName_A" }, Array.Empty<Row>()),
            (new[] { "qualityReviewResultID", "qualityReviewResultName_A" }, Array.Empty<Row>()),
            (new[] { "priorityID", "priorityName_A" }, Array.Empty<Row>()),
            (new[] { "ticketClassID", "ticketClassName_A" }, Array.Empty<Row>()),
            (new[] { "clarificationReasonID", "clarificationReasonName_A" }, Array.Empty<Row>()),
            (new[] { "DSDID", "dsdName_A" }, Array.Empty<Row>()),
            (new[] { "usersID", "fullName_A", "DSDID" }, Array.Empty<Row>()),
            (new[] { "qualityReviewID", "ticketID_FK" }, Array.Empty<Row>()),
            (new[] { "ticketID_FK", "clarificationRequestID" }, Array.Empty<Row>()),
            (new[] { "requesterTypeID", "requesterTypeCode" }, Array.Empty<Row>()),
            (new[] { "residentInfoID", "FullName_A" }, Array.Empty<Row>()),
            (new[] { "buildingDetailsNo" }, Array.Empty<Row>()),
            (new[] { "ticketReasonID", "ticketReasonName_A", "serviceID_FK" }, Array.Empty<Row>())
        };

        return new SmartResponse
        {
            Success = true,
            Datasets = tables.Select(t => t.Rows.ToList()).ToList(),
            DatasetSchemas = tables.Select(t => t.Columns.ToList()).ToList()
        };
    }

    private static Row Ticket(long id, string[] scopeFields, bool scopeValue)
    {
        var row = new Row
        {
            ["ticketID"] = id,
            ["ticketNo"] = $"T-{id}",
            ["ticketStatusCode"] = "NEW",
            ["assignedUserID_FK"] = null
        };
        foreach (var field in scopeFields)
            row[field] = scopeValue;
        return row;
    }

    private sealed class TestSession : ISession
    {
        private readonly Dictionary<string, byte[]> _values = new();

        public string Id => "test";
        public bool IsAvailable => true;
        public IEnumerable<string> Keys => _values.Keys;
        public void Clear() => _values.Clear();
        public Task CommitAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task LoadAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public void Remove(string key) => _values.Remove(key);
        public void Set(string key, byte[] value) => _values[key] = value;
        public bool TryGetValue(string key, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out byte[]? value) =>
            _values.TryGetValue(key, out value);
    }
}
