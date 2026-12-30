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
/// Runs the TicketList action on fake Masters_DataLoad result sets and checks which actions
/// a ticket row offers: one main button for the next step, everything else in the row menu.
/// </summary>
public class TicketListActionTests
{
    private const string UserId = "50";
    private const string Assignee = "assignee";
    private const string Supervisor = "supervisor";
    private const string Outsider = "outsider";

    private static readonly string[] AllActions =
    {
        "ROUTE_TICKET", "ASSIGN_TICKET", "START_WORK", "RESOLVE_TICKET", "RESUME_TICKET",
        "RESPOND_CLARIFICATION", "SUBMIT_QUALITY_REVIEW", "FINALIZE_QUALITY_REVIEW", "PAUSE_TICKET",
        "REQUEST_CLARIFICATION", "REASSIGN_TICKET", "UPDATE_PRIORITY", "CREATE_CHILD_TICKET",
        "RAISE_ARBITRATION", "CLOSE_TICKET", "REOPEN_TICKET", "REJECT_TICKET"
    };

    [Theory]
    [InlineData("NEW", Supervisor, "ROUTE_TICKET", "REQUEST_CLARIFICATION,UPDATE_PRIORITY,REJECT_TICKET")]
    [InlineData("ROUTED", Supervisor, "ASSIGN_TICKET", "REQUEST_CLARIFICATION,UPDATE_PRIORITY")]
    [InlineData("ASSIGNED", Assignee, "START_WORK", "REQUEST_CLARIFICATION")]
    [InlineData("ASSIGNED", Supervisor, "", "REQUEST_CLARIFICATION,REASSIGN_TICKET,UPDATE_PRIORITY")]
    [InlineData("IN_PROGRESS", Assignee, "RESOLVE_TICKET", "PAUSE_TICKET,REQUEST_CLARIFICATION,CREATE_CHILD_TICKET,RAISE_ARBITRATION")]
    [InlineData("IN_PROGRESS", Supervisor, "", "REQUEST_CLARIFICATION,REASSIGN_TICKET,UPDATE_PRIORITY")]
    [InlineData("CLARIFICATION", Supervisor, "", "REASSIGN_TICKET,UPDATE_PRIORITY")]
    [InlineData("PAUSED", Assignee, "RESUME_TICKET", "")]
    [InlineData("PAUSED", Supervisor, "", "REASSIGN_TICKET,UPDATE_PRIORITY")]
    [InlineData("ARBITRATION", Supervisor, "", "")]
    [InlineData("RESOLVED", Outsider, "SUBMIT_QUALITY_REVIEW", "")]
    [InlineData("RESOLVED", Supervisor, "SUBMIT_QUALITY_REVIEW", "REOPEN_TICKET")]
    [InlineData("RESOLVED", Assignee, "", "")]
    [InlineData("CLOSED", Supervisor, "", "REOPEN_TICKET")]
    [InlineData("REOPENED", Supervisor, "ROUTE_TICKET", "UPDATE_PRIORITY,REJECT_TICKET")]
    [InlineData("REOPENED", Assignee, "START_WORK", "")]
    [InlineData("REJECTED", Supervisor, "", "")]
    [InlineData("NEW", Outsider, "", "")]
    [InlineData("IN_PROGRESS", Outsider, "", "")]
    [InlineData("CLOSED", Outsider, "", "")]
    public async Task Row_OffersOnlyWhatFitsItsStatusAndTheUser(string status, string user, string main, string menu)
    {
        var table = await LoadTableAsync(Ticket(status, user));

        Visible(table, TableActionPlacement.RowEnd).Should().Equal(Split(main));
        Visible(table, TableActionPlacement.RowEndMenu).Should().Equal(Split(menu));
    }

    [Fact]
    public async Task Clarification_IsAnsweredByTheUnitItWasSentTo()
    {
        var ticket = Ticket("CLARIFICATION", Outsider);
        ticket["isClarificationForMyUnit"] = true;

        Visible(await LoadTableAsync(ticket), TableActionPlacement.RowEnd).Should().Equal("RESPOND_CLARIFICATION");
    }

    [Fact]
    public async Task UnitMemberWhoDoesNotSupervise_CannotAskForClarification()
    {
        var workOnly = new[] { "START_WORK", "RESOLVE_TICKET", "PAUSE_TICKET", "REQUEST_CLARIFICATION" };

        Visible(await LoadTableAsync(Ticket("IN_PROGRESS", Supervisor), permissions: workOnly), TableActionPlacement.RowEndMenu)
            .Should().BeEmpty();
        Visible(await LoadTableAsync(Ticket("IN_PROGRESS", Assignee), permissions: workOnly), TableActionPlacement.RowEndMenu)
            .Should().Equal("PAUSE_TICKET", "REQUEST_CLARIFICATION");
    }

    [Fact]
    public async Task RecordedReview_OffersApprovalInsteadOfRecording()
    {
        var table = await LoadTableAsync(Ticket("RESOLVED", Outsider), pendingReview: true);

        Visible(table, TableActionPlacement.RowEnd).Should().Equal("FINALIZE_QUALITY_REVIEW");
    }

    [Fact]
    public async Task ResolvedTicketWithoutQualityReview_CanStillBeClosed()
    {
        var ticket = Ticket("RESOLVED", Supervisor);
        ticket["requiresQualityReview"] = false;
        var table = await LoadTableAsync(ticket);

        Visible(table, TableActionPlacement.RowEnd).Should().BeEmpty();
        Visible(table, TableActionPlacement.RowEndMenu).Should().Equal("CLOSE_TICKET", "REOPEN_TICKET");
    }

    [Fact]
    public async Task ChildTicket_IsHidden_WhenTheServiceDoesNotAllowIt()
    {
        var ticket = Ticket("IN_PROGRESS", Assignee);
        ticket["allowsChildTickets"] = false;

        Visible(await LoadTableAsync(ticket), TableActionPlacement.RowEndMenu).Should().NotContain("CREATE_CHILD_TICKET");
    }

    [Fact]
    public async Task ScopeFieldsMissingFromTheDatabase_KeepTheButtonsVisible()
    {
        var ticket = Ticket("NEW", Outsider);
        foreach (var field in new[] { "isAssignedToMe", "isInMyUnit", "isClarificationForMyUnit", "requiresQualityReview", "allowsChildTickets" })
            ticket.Remove(field);
        var table = await LoadTableAsync(ticket);

        Visible(table, TableActionPlacement.RowEnd).Should().Equal("ROUTE_TICKET");
        Visible(table, TableActionPlacement.RowEndMenu).Should().Equal("REQUEST_CLARIFICATION", "UPDATE_PRIORITY", "REJECT_TICKET");
    }

    [Fact]
    public async Task EveryAssignee_CanDoTheWork_NotOnlyTheFirstOne()
    {
        var ticket = Ticket("IN_PROGRESS", Assignee);
        ticket["assignedUserID_FK"] = 77;
        ticket["assignedUserIDs"] = $"77,{UserId}";

        Visible(await LoadTableAsync(ticket), TableActionPlacement.RowEnd).Should().Equal("RESOLVE_TICKET");
    }

    [Theory]
    [InlineData("ASSIGN_TICKET")]
    [InlineData("REASSIGN_TICKET")]
    public async Task Assignment_AcceptsSeveralEmployees(string action)
    {
        var table = await LoadTableAsync(Ticket("ASSIGNED", Supervisor));
        var form = table.Toolbar.CustomActions.Single(a => ActionType(a) == action).OpenForm!;

        form.Fields.Single(f => f.Name == "p02").Multiple.Should().BeTrue();
    }

    [Fact]
    public async Task Reassignment_StartsFromTheCurrentUnitAndAssignees()
    {
        var ticket = Ticket("ASSIGNED", Supervisor);
        ticket["currentDSDID_FK"] = 4;
        ticket["assignedUserIDs"] = "77,50";
        var table = await LoadTableAsync(ticket);

        var row = table.Rows.Single();
        row["reassignUserIDs"].Should().Be("77,50");
        row["reassignDSDID"]!.ToString().Should().Be("4");
        table.Columns.Should().NotContain(c => c.Field == "assignedUserIDs");
    }

    [Fact]
    public async Task EachAction_NeedsItsOwnPermission()
    {
        foreach (var action in AllActions)
        {
            var table = await LoadTableAsync(Ticket("NEW", Supervisor), permissions: new[] { action });
            table.Toolbar.CustomActions.Select(ActionType).Should().Equal(action);
        }
    }

    private static string[] Split(string actions) => actions.Split(',', StringSplitOptions.RemoveEmptyEntries);

    private static string? ActionType(TableAction action) =>
        action.OpenForm!.Fields.Single(f => f.Name == "ActionType").Value?.ToString();

    private static IEnumerable<string?> Visible(SmartTableDsModel table, TableActionPlacement placement)
    {
        var row = table.Rows.Single();
        return table.Toolbar.CustomActions
            .Where(a => a.Placement == placement && !a.Guards!.HideWhenAny.Any(rule => Matches(rule, row)))
            .Select(ActionType);
    }

    // Same comparison as sfCompare in sf-table.js for the operators the page uses.
    private static bool Matches(TableActionRule rule, Row row)
    {
        static string Text(object? value) => value is bool b ? (b ? "true" : "false") : value?.ToString() ?? "";
        var actual = Text(row.GetValueOrDefault(rule.Field));
        var expected = Text(rule.Value);
        return rule.Op switch
        {
            "eq" => actual == expected,
            "neq" => actual != expected,
            "notin" => !expected.Split(',').Contains(actual),
            _ => throw new NotSupportedException(rule.Op)
        };
    }

    private static Row Ticket(string status, string user) => new()
    {
        ["ticketID"] = 1L,
        ["ticketNo"] = "TKT-2026-00001",
        ["ticketStatusCode"] = status,
        ["assignedUserID_FK"] = user == Assignee ? 50 : 77,
        ["isAssignedToMe"] = user == Assignee,
        ["isInMyUnit"] = user == Supervisor,
        ["isClarificationForMyUnit"] = false,
        ["requiresQualityReview"] = true,
        ["allowsChildTickets"] = true
    };

    private static async Task<SmartTableDsModel> LoadTableAsync(Row ticket, bool pendingReview = false, string[]? permissions = null)
    {
        var result = await LoadPageAsync(permissions ?? AllActions, ticket, pendingReview);
        var page = result.Should().BeOfType<ViewResult>().Which.Model.Should().BeOfType<SmartPageViewModel>().Subject;
        return page.TableDS!;
    }

    private static async Task<IActionResult> LoadPageAsync(string[] permissions, Row ticket, bool pendingReview)
    {
        var engine = new Mock<ISmartComponentService>();
        engine.Setup(e => e.ExecuteAsync(It.IsAny<SmartRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(PageData(permissions, ticket, pendingReview));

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
    private static SmartResponse PageData(string[] permissions, Row ticket, bool pendingReview)
    {
        var tables = new (string[] Columns, Row[] Rows)[]
        {
            (new[] { "permissionTypeName_E" }, permissions.Select(p => new Row { ["permissionTypeName_E"] = p }).ToArray()),
            (ticket.Keys.ToArray(), new[] { ticket }),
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
            (new[] { "qualityReviewID", "ticketID_FK" }, pendingReview
                ? new[] { new Row { ["qualityReviewID"] = 9L, ["ticketID_FK"] = 1L } }
                : Array.Empty<Row>()),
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
