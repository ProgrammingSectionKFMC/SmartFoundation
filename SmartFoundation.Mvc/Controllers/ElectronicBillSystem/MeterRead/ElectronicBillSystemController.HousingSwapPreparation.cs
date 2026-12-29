using System;
using Microsoft.AspNetCore.Mvc;
using SmartFoundation.UI.ViewModels.SmartForm;
using SmartFoundation.UI.ViewModels.SmartPage;
using SmartFoundation.UI.ViewModels.SmartTable;
using System.Data;
using System.Linq;

namespace SmartFoundation.Mvc.Controllers.ElectronicBillSystem
{
    public partial class ElectronicBillSystemController : Controller
    {
        [HttpGet]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> HousingSwapPreparation([FromQuery(Name = "U")] long? requestId = null)
        {
            if (!InitPageContext(out var redirect))
                return redirect!;
            if (string.IsNullOrWhiteSpace(usersId) || IdaraId == null)
                return Unauthorized();

            ControllerName = nameof(ElectronicBillSystem);
            PageName = "HousingSwapPreparation";
            var spParameters = new object?[] { PageName, IdaraId, usersId, HostName, requestId?.ToString() };
            DataSet ds = await _mastersServies.GetDataLoadDataSetAsync(spParameters);
            SplitDataSet(ds);

            // التحقق من الصلاحيات
            if (permissionTable is null || permissionTable.Rows.Count == 0 || !permissionTable.Columns.Contains("permissionTypeName_E"))
            {
                TempData["Error"] = "تم رصد دخول غير مصرح به انت لاتملك صلاحية للوصول الى هذه الصفحة";
                return RedirectToAction("Index", "Home");
            }

            bool canINSERTHOUSINGSWAPMETERREAD = false;
            bool canUPDATEHOUSINGSWAPMETERREAD = false;
            bool canAPPROVEHOUSINGSWAPMETERREAD = false;
            // صلاحيات
            foreach (DataRow row in permissionTable.Rows)
            {
                var permissionName = row["permissionTypeName_E"]?.ToString()?.Trim().ToUpper();
                if (permissionName == "INSERTHOUSINGSWAPMETERREAD") canINSERTHOUSINGSWAPMETERREAD = true;
                if (permissionName == "UPDATEHOUSINGSWAPMETERREAD") canUPDATEHOUSINGSWAPMETERREAD = true;
                if (permissionName == "APPROVEHOUSINGSWAPMETERREAD") canAPPROVEHOUSINGSWAPMETERREAD = true;
            }
            if (ds.Tables.Count != 3 || !ds.Tables[2].Columns.Contains("RequestLabel") || !ds.Tables[1].Columns.Contains("BaselineID") ||
                (!canINSERTHOUSINGSWAPMETERREAD && !canUPDATEHOUSINGSWAPMETERREAD && !canAPPROVEHOUSINGSWAPMETERREAD))
                return Forbid();
            var requestOptions = new List<OptionItem>();
            foreach (DataRow row in ds.Tables[2].Rows)
            {
                requestOptions.Add(new OptionItem
                {
                    Value = row["RequestID"].ToString() ?? string.Empty,
                    Text = row["RequestLabel"].ToString() ?? string.Empty
                });
            }

            bool ready = requestId.HasValue && ds.Tables[1].Rows.Count > 0 &&
                requestOptions.Any(option => option.Value == requestId.Value.ToString());
            var form = new FormConfig
            {
                Fields = new List<FieldConfig>
                {
                    new FieldConfig
                    {
                        SectionTitle = "اختيار طلب التبديل",
                        Name = "WaitingList",
                        Type = "select",
                        Select2 = true,
                        Options = requestOptions,
                        ColCss = "6",
                        Placeholder = "اختر طلب التبديل",
                        Icon = "fa fa-user",
                        Value = ready ? requestId?.ToString() : null,
                        OnChangeJs = "sfNav(this)",
                        NavUrl = "/ElectronicBillSystem/HousingSwapPreparation",
                        NavKey = "U"
                    }
                },
                Buttons = new List<FormButtonConfig>()
            };
            var currentUrl = Request.Path + Request.QueryString;
            var INSERTFields = new List<FieldConfig>
            {
                new FieldConfig { Name = "pageName_", Type = "hidden", Value = PageName },
                new FieldConfig { Name = "ActionType", Type = "hidden", Value = "INSERTHOUSINGSWAPMETERREAD" },
                new FieldConfig { Name = "redirectUrl", Type = "hidden", Value = currentUrl },
                new FieldConfig { Name = "redirectAction", Type = "hidden", Value = PageName },
                new FieldConfig { Name = "redirectController", Type = "hidden", Value = ControllerName },
                new FieldConfig { Name = "MeterRowID", Type = "hidden" },
                new FieldConfig { Name = "p01", Type = "hidden" },
                new FieldConfig { Name = "p24", Type = "hidden" },
                new FieldConfig { Name = "p31", Type = "hidden" },
                new FieldConfig { Name = "p35", Type = "hidden" },
                new FieldConfig { Name = "p36", Type = "hidden" },
                new FieldConfig { Name = "meterNo", Label = "رقم العداد", Type = "text", Readonly = true, ColCss = "6" },
                new FieldConfig
                    {
                        Name = "p37",
                        Label = "القراءة الجديدة",
                        Type = "search",
                        TextMode = "numeric",
                        ColCss = "6",
                        Required = true,
                        ExtraButton = new Dictionary<string, object?>
                        {
                            ["Text"] = "تحقق",
                            ["ClassName"] = "btn btn-warning",
                            ["SlotKey"] = "m3"
                        }
                    },
                new FieldConfig { Name = "p50", Label = "القراءة أقل من السابقة أو مساوية لها. أؤكد صحتها بعد مراجعة العداد", Type = "checkbox",Required = true,ColCss = "12" },
                    new FieldConfig { Name = "p99", Type = "hidden", Value = "0" },
            };

            var UPDATEFields = new List<FieldConfig>
            {
                new FieldConfig { Name = "pageName_", Type = "hidden", Value = PageName },
                new FieldConfig { Name = "ActionType", Type = "hidden", Value = "UPDATEHOUSINGSWAPMETERREAD" },
                new FieldConfig { Name = "redirectUrl", Type = "hidden", Value = currentUrl },
                new FieldConfig { Name = "redirectAction", Type = "hidden", Value = PageName },
                new FieldConfig { Name = "redirectController", Type = "hidden", Value = ControllerName },
                new FieldConfig { Name = "MeterRowID", Type = "hidden" },
                new FieldConfig { Name = "p01", Type = "hidden" },
                new FieldConfig { Name = "p24", Type = "hidden" },
                new FieldConfig { Name = "p31", Type = "hidden" },
                new FieldConfig { Name = "p35", Type = "hidden" },
                new FieldConfig { Name = "p36", Type = "hidden" },
                new FieldConfig { Name = "p38", Type = "hidden" },
                new FieldConfig { Name = "meterNo", Label = "رقم العداد", Type = "text", Readonly = true, ColCss = "6" },
                new FieldConfig
                    {
                        Name = "p37",
                        Label = "القراءة الجديدة",
                        Type = "search",
                        TextMode = "numeric",
                        ColCss = "6",
                        Required = true,
                        ExtraButton = new Dictionary<string, object?>
                        {
                            ["Text"] = "تحقق",
                            ["ClassName"] = "btn btn-warning",
                            ["SlotKey"] = "m3"
                        }
                    },
                new FieldConfig { Name = "p50", Label = "القراءة أقل من السابقة أو مساوية لها. أؤكد صحتها بعد مراجعة العداد", Type = "checkbox",Required = true,ColCss = "12" },
                    new FieldConfig { Name = "p99", Type = "hidden", Value = "0" },
                new FieldConfig { Name = "p23", Label = "سبب التعديل", Type = "textarea", Required = true, MaxLength = 1000, ColCss = "12" },
            };

            var batch = ds.Tables[1].Rows.Cast<DataRow>()
                .OrderBy(x => Convert.ToInt64(x["housingSwapBuildingReservationID"]))
                .ThenBy(x => Convert.ToInt64(x["meterID"])).ToArray();
            // Two homes are reserved, but only eligible consumption meters produce rows.
            var complete = ready && batch.Length > 0 &&
                batch.All(x => !x.IsNull("housingSwapMeterReadID") && !x.IsNull("meterReadValue")
                    && x.IsNull("approvedAt") && !x.IsNull("MeterReadRowVersionToken")
                    && !string.IsNullOrWhiteSpace(x["MeterReadRowVersionToken"].ToString())
                    && Convert.ToInt64(x["ActionID"]) == requestId
                    && !x.IsNull("RowVersionToken") && !x.IsNull("SwapRowVersionToken")
                    && x["RowVersionToken"].ToString() == batch[0]["RowVersionToken"].ToString()
                    && x["SwapRowVersionToken"].ToString() == batch[0]["SwapRowVersionToken"].ToString())
                && batch.Select(x => Convert.ToInt64(x["meterID"])).Distinct().Count() == batch.Length
                && batch.Select(x => Convert.ToInt64(x["housingSwapBuildingReservationID"])).Distinct().Count() <= 2;
            var snapshot = string.Concat(batch.Select(x => x["MeterReadRowVersionToken"].ToString()));
            using var sha = System.Security.Cryptography.SHA256.Create();
            var stamp = "0x" + BitConverter.ToString(sha.ComputeHash(
                System.Text.Encoding.Unicode.GetBytes(snapshot))).Replace("-", "");
            var APPROVEFields = new List<FieldConfig>
            {
                new FieldConfig { Name = "pageName_", Type = "hidden", Value = PageName },
                new FieldConfig { Name = "ActionType", Type = "hidden", Value = "APPROVEHOUSINGSWAPMETERREAD" },
                new FieldConfig { Name = "redirectUrl", Type = "hidden", Value = currentUrl },
                new FieldConfig { Name = "redirectAction", Type = "hidden", Value = PageName },
                new FieldConfig { Name = "redirectController", Type = "hidden", Value = ControllerName },
                new FieldConfig { Name = "p01", Type = "hidden", Value = requestId?.ToString() },
                new FieldConfig { Name = "p24", Type = "hidden", Value = complete ? batch[0]["RowVersionToken"].ToString() : null },
                new FieldConfig { Name = "p31", Type = "hidden", Value = complete ? batch[0]["SwapRowVersionToken"].ToString() : null },
                new FieldConfig { Name = "p38", Type = "hidden", Value = complete ? stamp : null },
            };

            // عناوين الأعمدة بالعربي
            var extraCtx2 = new Dictionary<string, object?>
            {
                ["idaraID"] = IdaraId,
                ["entrydata"] = usersId,
                ["hostname"] = HostName
            };

            var extraRequestBase2 = new Dictionary<string, object?>
            {
                ["pageName_"] = PageName,
                ["ActionType"] = "INSERTHOUSINGSWAPMETERREAD",
                ["tableIndex"] = 0
            };

            var visibleFieldsextraMeta2 = new List<string> { "Kind", "meterNo", "LastRead", "CurrentRead", "ReadDiff", "PRICE", "PRICETAX", "ServicePriceWithTAX", "TotalPrice" };
            var extraMeta2 = new Dictionary<string, object?>
            {


                ["EnableSearch"] = false,
                ["ShowMeta"] = false,
                ["PageSize"] = 5,
                ["Sortable"] = false,
                ["showRowNumbers"] = false,

                ["extraSlotKey"] = "m3",
                ["extraTitle"] = "التحقق من قراءة التبديل",
                ["useRowExtra"] = true,
                ["lazyExtra"] = true,
                ["extraEndpoint"] = "/crud/extradataload",
                ["allowNoSelection"] = true,



                ["extraTriggerMode"] = "button",
                ["extraTriggerField"] = "p37",
                ["extraButtonText"] = "تحقق",

                ["ctx"] = extraCtx2,
                ["extraRequest"] = extraRequestBase2,

                ["extraParamMap"] = new Dictionary<string, string>
                {
                    ["parameter_01"] = "p35",
                    ["parameter_04"] = "p37",
                    ["parameter_02"] = "p36"
                },

                ["verifyField"] = "p99",
                ["verifyResetFields"] = new List<string> { "p36", "p37" },
                ["verifyRequiredMessage"] = "يجب الضغط على زر التحقق أولاً قبل الحفظ",

                ["rowColorColumn"] = "checks",
                ["rowColorOperator"] = "=",
                ["rowColorValue"] = "0",
                ["rowColorTrueStyle"] = "background:#f74f53;color:#ffffff;",
                ["rowColorFalseStyle"] = "",










                ["toggleField"] = "p50",
                ["toggleColumn"] = "checks",
                ["toggleOperator"] = "=",
                ["toggleValue"] = 0,
                ["toggleDefaultHidden"] = true,
                ["toggleRequiredWhenShown"] = true,










                ["visibleFields"] = visibleFieldsextraMeta2,






                ["headerMap"] = new Dictionary<string, string>
                {
                    ["Kind"] = "نوع القراءة",
                    ["meterNo"] = "رقم العداد",
                    ["LastRead"] = "القراءة السابقة",
                    ["CurrentRead"] = "القراءة الحالية",
                    ["ReadDiff"] = "فرق القراءة",
                    ["PRICE"] = "المبلغ",
                    ["PRICETAX"] = "الضريبة",
                    ["ServicePriceWithTAX"] = "رسوم الخدمة",
                    ["TotalPrice"] = "الاجمالي"
                }
            };

            var updateMeta = new Dictionary<string, object?>(extraMeta2)
            {
                ["extraRequest"] = new Dictionary<string, object?>(extraRequestBase2)
                {
                    ["ActionType"] = "UPDATEHOUSINGSWAPMETERREAD"
                }
            };
            var rowsList2 = new List<Dictionary<string, object?>>();
            var dynamicColumns2 = new List<TableColumn>();

            // عناوين الأعمدة بالعربي
            var headerMap2 = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["ActionID"] = "رقم الطلب",
                ["buildingDetailsNo"] = "رقم المنزل",
                ["meterNo"] = "رقم العداد",
                ["BaselineValue"] = "القراءة السابقة",
                ["meterReadValue"] = "قراءة التبديل",

            };

            foreach (DataColumn c in ds.Tables[1].Columns)
            {
                string colType = "text";
                var t = c.DataType;
                if (t == typeof(bool)) colType = "bool";
                else if (t == typeof(DateTime)) colType = "date";
                else if (t == typeof(byte) || t == typeof(short) || t == typeof(int) || t == typeof(long)
                         || t == typeof(float) || t == typeof(double) || t == typeof(decimal))
                    colType = "number";

                if (new[] { "NationalID", "GeneralNo", "secondNationalID", "secondGeneralNo" }.Contains(c.ColumnName, StringComparer.OrdinalIgnoreCase)) colType = "text";

                dynamicColumns2.Add(new TableColumn
                {
                    Field = c.ColumnName,
                    Label = headerMap2.TryGetValue(c.ColumnName, out var label) ? label : c.ColumnName,
                    Type = colType,
                    Sortable = true,
                    Visible = headerMap2.ContainsKey(c.ColumnName),
                    ShowInModal = headerMap2.ContainsKey(c.ColumnName),
                    ShowInExport = false
                });
            }

            // الصفوف
            foreach (DataRow r in ds.Tables[1].Rows)
            {
                var dict = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
                foreach (DataColumn c in ds.Tables[1].Columns)
                {
                    var val = r[c];
                    dict[c.ColumnName] = val == DBNull.Value ? null : val;
                }


                dict["MeterRowID"] = $"{r["housingSwapBuildingReservationID"]}-{r["meterID"]}";
                dict["MeterState"] = !r.IsNull("approvedAt") ? "LOCKED"
                    : r.IsNull("housingSwapMeterReadID") ? "NEW" : "EDIT";
                dict["p01"] = r["ActionID"];
                dict["p24"] = r["RowVersionToken"];
                dict["p31"] = r["SwapRowVersionToken"];
                dict["p35"] = dict["housingSwapBuildingReservationID"];
                dict["p36"] = dict["meterID"];
                dict["p37"] = dict["meterReadValue"];
                dict["p38"] = dict["MeterReadRowVersionToken"];
                rowsList2.Add(dict);
            }

            var dsModel2 = new SmartTableDsModel
            {
                PageTitle = "قراءة عدادات تبديل السكن",
                PanelTitle = "قراءات العدادات",
                TabelLabel = "قراءات العدادات",
                Columns = dynamicColumns2,
                Rows = rowsList2,
                RowIdField = "MeterRowID",
                StorageKey = $"HousingSwapPending-{requestId}",
                PageSize = 10,
                PageSizes = new List<int> { 10, 25, 50, 200 },
                QuickSearchFields = dynamicColumns2.Where(c => c.Visible).Select(c => c.Field).ToList(),
                Searchable = true,
                AllowExport = false,
                ShowPageSizeSelector = true,
                EnableCellCopy = true,
                Toolbar = new TableToolbarConfig
                {
                    ShowRefresh = false,
                    ShowColumns = true,
                    ShowExportCsv = false,
                    ShowExportExcel = false,
                    ShowPrint = false,
                    ShowPrint1 = false,
                    ShowPrint2 = false,
                    ShowPrint3 = false,
                    ShowBulkDelete = false,
                    ShowEdit = canINSERTHOUSINGSWAPMETERREAD,
                    ShowEdit1 = canUPDATEHOUSINGSWAPMETERREAD,
                    ShowDelete1 = canAPPROVEHOUSINGSWAPMETERREAD,
                    EnableDelete1 = complete && canAPPROVEHOUSINGSWAPMETERREAD,
                    Edit = new TableAction
                    {
                        Label = "تسجيل قراءة العداد",
                        Meta = extraMeta2,
                        Icon = "fa-solid fa-plus",
                        Color = "primary",
                        IsEdit = true,
                        OpenModal = true,
                        ModalTitle = "تسجيل قراءة العداد",
                        OnBeforeOpenJs = "sfRouteEditForm(table, act);",
                        OpenForm = new FormConfig
                        {
                            FormId = "HousingSwapPreparationINSERT",
                            Title = "تسجيل قراءة العداد",
                            Method = "post",
                            ActionUrl = "/crud/update",
                            SubmitText = "تسجيل قراءة العداد",
                            CancelText = "إلغاء",
                            Fields = INSERTFields
                        },
                        RequireSelection = true,
                        MinSelection = 1,
                        MaxSelection = 1,
                        Guards = new TableActionGuards
                        {
                            AppliesTo = "any",
                            DisableWhenAny = new List<TableActionRule>
                            {
                                new TableActionRule
                                {
                                    Field = "MeterState",
                                    Op = "notin",
                                    Value = "NEW",
                                    Message = "لا يمكن تنفيذ العملية في الحالة الحالية",
                                    Priority = 3
                                }
                            }
                        }
                    },
                    Edit1 = new TableAction
                    {
                        Label = "تعديل قراءة العداد",
                        Meta = updateMeta,
                        Icon = "fa-solid fa-pen",
                        Color = "primary",
                        IsEdit = true,
                        OpenModal = true,
                        ModalTitle = "تعديل قراءة العداد",
                        OnBeforeOpenJs = "sfRouteEditForm(table, act);",
                        OpenForm = new FormConfig
                        {
                            FormId = "HousingSwapPreparationUPDATE",
                            Title = "تعديل قراءة العداد",
                            Method = "post",
                            ActionUrl = "/crud/update",
                            SubmitText = "تعديل قراءة العداد",
                            CancelText = "إلغاء",
                            Fields = UPDATEFields
                        },
                        RequireSelection = true,
                        MinSelection = 1,
                        MaxSelection = 1,
                        Guards = new TableActionGuards
                        {
                            AppliesTo = "any",
                            DisableWhenAny = new List<TableActionRule>
                            {
                                new TableActionRule
                                {
                                    Field = "MeterState",
                                    Op = "notin",
                                    Value = "EDIT",
                                    Message = "لا يمكن تنفيذ العملية في الحالة الحالية",
                                    Priority = 3
                                }
                            }
                        }
                    },
                    Delete1 = new TableAction
                    {
                        Label = "اعتماد القراءات",
                        Icon = "fa-solid fa-check",
                        Color = "success",
                        IsEdit = false,
                        RequireSelection = false,
                        MinSelection = 0,
                        OpenModal = true,
                        ModalTitle = "اعتماد القراءات",
                        ModalMessage = $"تأكيد اعتماد جميع قراءات الطلب رقم {requestId} وعددها {batch.Length}؟",
                        OpenForm = new FormConfig
                        {
                            FormId = "HousingSwapPreparationAPPROVE",
                            Title = "اعتماد القراءات",
                            Method = "post",
                            ActionUrl = "/crud/update",
                            Fields = APPROVEFields,
                            SubmitText = "اعتماد القراءات",
                            CancelText = "إلغاء"
                        }
                    },
                }
            };

            var page = new SmartPageViewModel
            {
                PageTitle = dsModel2.PageTitle,
                PanelTitle = "قراءة عدادات تبديل السكن",
                PanelIcon = "fa-solid fa-gauge-high",
                Alerts = ready && !complete && canAPPROVEHOUSINGSWAPMETERREAD
                    ? new List<SmartPageAlert> { new SmartPageAlert {
                        Tone = "warning", Title = "اعتماد القراءات",
                        Message = "تحقق من تسجيل جميع قراءات العدادات الاستهلاكية المطلوبة للطلب، ثم حدّث الصفحة.",
                        Dismissible = true } }
                    : requestOptions.Count == 0
                    ? new List<SmartPageAlert>
                    {
                        new SmartPageAlert
                        {
                            Tone = "success",
                            Title = "حالة القراءات",
                            Message = "لا توجد قراءات تبديل مطلوبة حاليًا.",
                            Icon = "fa-solid fa-circle-check",
                            Dismissible = true
                        }
                    }
                    : new List<SmartPageAlert>(),
                Form = form,
                TableDS = ready ? dsModel2 : null
            };
            return View("MeterRead/HousingSwapPreparation", page);
        }
    }
}
