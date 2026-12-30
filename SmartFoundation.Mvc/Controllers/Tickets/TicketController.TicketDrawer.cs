using Microsoft.AspNetCore.Mvc;
using SmartFoundation.Mvc.Services.DataLoad;
using System.Data;

namespace SmartFoundation.Mvc.Controllers.Tickets
{
    /// <summary>
    /// Read-only ticket view rendered inside the TicketList SmartDrawer.
    /// </summary>
    public class TicketDrawerViewModel
    {
        public Dictionary<string, object?> Ticket { get; set; } = new();
        public List<Dictionary<string, object?>> History { get; set; } = new();
        public List<Dictionary<string, object?>> ChildTickets { get; set; } = new();
        public List<Dictionary<string, object?>> PauseSessions { get; set; } = new();
        public List<Dictionary<string, object?>> QualityReviews { get; set; } = new();
        public List<Dictionary<string, object?>> ClarificationRequests { get; set; } = new();
        public List<Dictionary<string, object?>> Attachments { get; set; } = new();
        public bool CanUploadAttachment { get; set; }
    }

    public partial class TicketController : Controller
    {
        /// <summary>
        /// Returns the ticket drawer content as a partial view for the given ticket.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> TicketDrawer([FromServices] RequestScopedDataLoadService requestDataLoad, int id)
        {
            //  قراءة السيشن والكونتكست
            if (!InitPageContext(out _) || string.IsNullOrWhiteSpace(usersId))
                return Unauthorized();

            if (id <= 0)
                return BadRequest();

            if (!await LoadTicketDrawerAsync(requestDataLoad, id))
                return StatusCode(StatusCodes.Status403Forbidden);

            if (dt2 == null || dt2.Rows.Count == 0)
                return NotFound();

            var model = new TicketDrawerViewModel
            {
                Ticket = ConvertTableToDictionaryList(dt2)[0],
                History = ConvertTableToDictionaryList(dt3),
                ChildTickets = ConvertTableToDictionaryList(dt4),
                PauseSessions = ConvertTableToDictionaryList(dt5),
                QualityReviews = ConvertTableToDictionaryList(dt6),
                ClarificationRequests = ConvertTableToDictionaryList(dt7),
                Attachments = ConvertTableToDictionaryList(dt8),
                CanUploadAttachment = CanAttachToLoadedTicket()
            };

            return PartialView("_TicketDrawer", model);
        }

        /// <summary>
        /// Loads the drawer tables for a ticket. Returns false when the user cannot read tickets.
        /// </summary>
        private async Task<bool> LoadTicketDrawerAsync(RequestScopedDataLoadService requestDataLoad, int ticketId)
        {
            ControllerName = "Ticket";
            PageName = "TicketDrawer";

            var pageParameters = new Dictionary<string, object?>(
               StringComparer.OrdinalIgnoreCase)
            {
                ["pageName_"] = PageName,
                ["parameter_01"] = ticketId
            };

            if (IdaraId != null)
                pageParameters["idaraID"] = Convert.ToInt32(IdaraId);

            if (usersId != null)
                pageParameters["entrydata"] = Convert.ToInt32(usersId);

            if (HostName != null)
                pageParameters["hostname"] = HostName;

            // Masters_DataLoad -> [Tickets].[TicketDrawerDL]
            // [0] الصلاحيات  [1] صلاحيات صفحة قائمة التذاكر  [2] بيانات التذكرة  [3] سجل الإجراءات
            // [4] التذاكر الفرعية  [5] فترات الإيقاف  [6] مراجعات الجودة  [7] طلبات التوضيح  [8] المرفقات
            DataSet ds = await requestDataLoad.GetDataLoadDataSetAsync(pageParameters);

            //  تقسيم الداتا سيت للجدول الأول + جداول أخرى
            SplitDataSet(ds);

            //  التحقق من الصلاحيات: النافذة تابعة لقائمة التذاكر وقراءة التذكرة تتطلب SELECT هناك
            //  (TicketDrawerDL لا يُرجع بيانات التذكرة أصلاً بدون هذه الصلاحية)
            return HasTicketListPermission("SELECT");
        }

        // The permission allows attaching in general; canAttach (TicketDrawerDL) says whether it applies to this ticket.
        private bool CanAttachToLoadedTicket() =>
            HasTicketListPermission("UPLOAD_ATTACHMENT") &&
            dt2 is { Rows.Count: > 0 } &&
            (!dt2.Columns.Contains("canAttach") || dt2.Rows[0]["canAttach"] is not false);

        // dt1 = صلاحيات المستخدم على صفحة TicketList، بعد LoadTicketDrawerAsync
        private bool HasTicketListPermission(string permission) =>
            dt1 != null && dt1.Columns.Contains("permissionTypeName_E") &&
            dt1.Rows.Cast<DataRow>().Any(row => string.Equals(
                row["permissionTypeName_E"]?.ToString()?.Trim(), permission, StringComparison.OrdinalIgnoreCase));
    }
}
