using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;
using SmartFoundation.Application.Services;
using SmartFoundation.Mvc.Middleware;
using SmartFoundation.Mvc.Services.DataLoad;
using System.Data;

namespace SmartFoundation.Mvc.Controllers.Tickets
{
    public partial class TicketController : Controller
    {
        // Stored in Tickets.TicketAttachment.filePath. The folder is outside wwwroot, so files are
        // only reachable through TicketAttachment, which checks access to the ticket.
        internal const string AttachmentPathPrefix = "PrivateUploads/Tickets/";

        private string AttachmentDirectory =>
            Path.Combine(_env.ContentRootPath, "PrivateUploads", "Tickets");

        /// <summary>
        /// Attaches one file to a ticket. Called from the ticket drawer; returns JSON { success, message }.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(TicketAttachmentFilePolicy.MaxFileSizeBytes + 1024 * 1024)]
        [RequestFormLimits(MultipartBodyLengthLimit = TicketAttachmentFilePolicy.MaxFileSizeBytes + 1024 * 1024)]
        public async Task<IActionResult> UploadTicketAttachment(
            [FromServices] RequestScopedDataLoadService requestDataLoad,
            [FromServices] IConfiguration configuration,
            [FromServices] ILogger<GlobalExceptionMiddleware> logger,
            int ticketId,
            IFormFile? file)
        {
            if (!InitPageContext(out _) || string.IsNullOrWhiteSpace(usersId))
                return Unauthorized();

            if (ticketId <= 0 || file is null)
                return AttachmentResult(false, "لم يتم اختيار ملف.");

            string? storedPath = null;
            var recorded = false;
            try
            {
                // Check access before anything is written to disk; Masters_CRUD checks the permission again.
                if (!await LoadTicketDrawerAsync(requestDataLoad, ticketId) || !HasTicketListPermission("UPLOAD_ATTACHMENT"))
                    return AttachmentResult(false, "عفوا لاتملك صلاحية لهذه العملية");

                if (dt2 == null || dt2.Rows.Count == 0)
                    return AttachmentResult(false, "لم يتم العثور على التذكرة.");

                if (!CanAttachToLoadedTicket())
                    return AttachmentResult(false, "لا يمكنك إضافة مرفق على تذكرة ليس لك علاقة بها");

                var fileName = TicketAttachmentFilePolicy.CleanFileName(file.FileName);
                await using var content = file.OpenReadStream();
                var error = TicketAttachmentFilePolicy.Validate(fileName, content);
                if (error != null)
                    return AttachmentResult(false, error);

                var storedName = Guid.NewGuid().ToString("N") + Path.GetExtension(fileName).ToLowerInvariant();
                Directory.CreateDirectory(AttachmentDirectory);
                storedPath = Path.Combine(AttachmentDirectory, storedName);
                await using (var target = new FileStream(storedPath, FileMode.CreateNew))
                    await content.CopyToAsync(target);

                // Masters_CRUD -> [Tickets].[TicketSP] UPLOAD_ATTACHMENT
                var ds = await _mastersServies.GetCrudDataSetAsync(new Dictionary<string, object?>
                {
                    ["pageName_"] = "TicketList",
                    ["ActionType"] = "UPLOAD_ATTACHMENT",
                    ["idaraID"] = Convert.ToInt32(IdaraId),
                    ["entrydata"] = Convert.ToInt32(usersId),
                    ["hostname"] = HostName,
                    ["parameter_01"] = ticketId,
                    ["parameter_02"] = fileName,
                    ["parameter_03"] = storedName,
                    ["parameter_04"] = AttachmentPathPrefix + storedName,
                    ["parameter_05"] = file.Length,
                    ["parameter_06"] = TicketAttachmentFilePolicy.GetContentType(fileName),
                    ["parameter_07"] = "GENERAL"
                });

                var result = ds.Tables.Cast<DataTable>()
                    .FirstOrDefault(t => t.Rows.Count > 0 && t.Columns.Contains("IsSuccessful"))?.Rows[0];
                recorded = result != null && result["IsSuccessful"]?.ToString() is "1" or "True";
                var message = result?.Table.Columns.Contains("Message_") == true ? result["Message_"]?.ToString() : null;

                return AttachmentResult(recorded, !string.IsNullOrWhiteSpace(message)
                    ? message
                    : recorded ? "تم رفع المرفق بنجاح" : "تعذر رفع المرفق.");
            }
            catch (Exception ex)
            {
                var errorId = await GlobalExceptionMiddleware.TryLogHandledExceptionAsync(
                    HttpContext, ex, configuration, logger);
                return AttachmentResult(false, errorId.HasValue
                    ? $"حدث خطأ أثناء رفع المرفق. رمز الخطأ: {errorId.Value}"
                    : "حدث خطأ أثناء رفع المرفق. يرجى التواصل مع الدعم الفني.");
            }
            finally
            {
                // Do not keep files that have no database record.
                if (!recorded && storedPath != null)
                {
                    try
                    {
                        System.IO.File.Delete(storedPath);
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                    {
                        logger.LogWarning(ex, "Could not delete unrecorded ticket attachment {Path}", storedPath);
                    }
                }
            }
        }

        /// <summary>
        /// Returns a ticket attachment to users who can read the ticket.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> TicketAttachment(
            [FromServices] RequestScopedDataLoadService requestDataLoad, int ticketId, long attachmentId)
        {
            if (!InitPageContext(out var redirect))
                return redirect!;

            if (ticketId <= 0 || attachmentId <= 0)
                return BadRequest();

            if (!await LoadTicketDrawerAsync(requestDataLoad, ticketId))
                return StatusCode(StatusCodes.Status403Forbidden);

            var attachment = ConvertTableToDictionaryList(dt8).FirstOrDefault(a =>
                a.GetValueOrDefault("ticketAttachmentID")?.ToString() == attachmentId.ToString());
            if (attachment is null)
                return NotFound();

            var storedName = Path.GetFileName(attachment.GetValueOrDefault("storedFileName")?.ToString() ?? "");
            var contentType = TicketAttachmentFilePolicy.GetContentType(storedName);
            var path = Path.Combine(AttachmentDirectory, storedName);
            if (contentType is null || !System.IO.File.Exists(path))
                return NotFound();

            var disposition = new ContentDispositionHeaderValue(
                TicketAttachmentFilePolicy.CanDisplayInline(contentType) ? "inline" : "attachment");
            disposition.SetHttpFileName(attachment.GetValueOrDefault("fileName")?.ToString() ?? storedName);
            Response.Headers.ContentDisposition = disposition.ToString();
            Response.Headers.CacheControl = "private, no-store";
            return PhysicalFile(path, contentType);
        }

        private JsonResult AttachmentResult(bool success, string message) => Json(new { success, message });
    }
}
