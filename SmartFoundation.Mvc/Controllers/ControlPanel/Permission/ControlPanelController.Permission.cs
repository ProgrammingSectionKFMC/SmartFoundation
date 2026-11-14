using Microsoft.AspNetCore.Mvc;
using SmartFoundation.UI.ViewModels.SmartForm;
using SmartFoundation.UI.ViewModels.SmartPage;
using SmartFoundation.UI.ViewModels.SmartTable;
using System.Data;
using System.Text.Json;
using SmartFoundation.Mvc.Services.DataLoad;


namespace SmartFoundation.Mvc.Controllers.ControlPanel
{
    public partial class ControlPanelController : Controller
    {
        public async Task<IActionResult> Permission(
    [FromServices] RequestScopedDataLoadService requestDataLoad,
    [FromQuery(Name = "S")] string? SearchID_ = null,
    [FromQuery(Name = "U")] string? UserID_ = null,
    [FromQuery(Name = "di")] string? distributorID_ = null,
    [FromQuery(Name = "Ro")] string? RoleID_ = null,
    [FromQuery(Name = "Ida")] string? Idara_ = null,
    [FromQuery(Name = "Dep")] string? Dept_ = null,
    [FromQuery(Name = "Sec")] string? Section_ = null,
    [FromQuery(Name = "Div")] string? Divison_ = null)
        {
            if (!InitPageContext(out IActionResult? redirectResult))
                return redirectResult!;

            if (string.IsNullOrWhiteSpace(usersId))
            {
                return RedirectToAction("Index", "Login", new { logout = 4 });
            }

            UserID_ = string.IsNullOrWhiteSpace(UserID_) ? null : UserID_.Trim();
            distributorID_ = string.IsNullOrWhiteSpace(distributorID_) ? null : distributorID_.Trim();
            Idara_ = string.IsNullOrWhiteSpace(Idara_) ? null : Idara_.Trim();
            Dept_ = string.IsNullOrWhiteSpace(Dept_) ? null : Dept_.Trim();
            Section_ = string.IsNullOrWhiteSpace(Section_) ? null : Section_.Trim();
            Divison_ = string.IsNullOrWhiteSpace(Divison_) ? null : Divison_.Trim();

            bool ready =
                SearchID_ == "1" ? !string.IsNullOrWhiteSpace(UserID_) :
                SearchID_ == "2" ? !string.IsNullOrWhiteSpace(distributorID_) :
                SearchID_ == "3" ? !string.IsNullOrWhiteSpace(RoleID_) :
                SearchID_ == "4" ? !string.IsNullOrWhiteSpace(Idara_) :
                SearchID_ == "5" ? !string.IsNullOrWhiteSpace(Dept_) : false;

            ControllerName = nameof(ControlPanel);
            PageName = nameof(Permission);

            //var spParameters = new object?[] { "Permission", IdaraId, usersId, HostName, SearchID_, UserID_, distributorID_, RoleID_, Idara_,Dept_,Section_,Divison_ };

            //var spParameters = new object?[] { "Permission", IdaraID, userID, HostName, SearchID_, UserID_, distributorID_, RoleID_, Idara_, Dept_, Section_, Divison_ };


            var ddlParameters = new Dictionary<string, object?>(
               StringComparer.OrdinalIgnoreCase)
            {
                ["pageName_"] = PageName ?? "Permission"
            };



            if (IdaraId != null)
                ddlParameters["idaraID"] = Convert.ToInt32(IdaraId);

            if (usersId != null)
                ddlParameters["entrydata"] = Convert.ToInt32(usersId);

            if (HostName != null)
                ddlParameters["hostname"] = HostName;

            // معاملات تحميل بيانات الصفحة.
            // نضيف رقم الهوية فقط عند وجوده.
            var pageParameters = new Dictionary<string, object?>(
                ddlParameters,
                StringComparer.OrdinalIgnoreCase);


            if (SearchID_ != null)
                pageParameters["parameter_01"] = SearchID_;
            if (UserID_ != null)
                pageParameters["parameter_02"] = UserID_;
            if (distributorID_ != null)
                pageParameters["parameter_03"] = distributorID_;
            if (RoleID_ != null)
                pageParameters["parameter_04"] = RoleID_;
            if (Idara_ != null)
                pageParameters["parameter_05"] = Idara_;
            if (Dept_ != null)
                pageParameters["parameter_06"] = Dept_;
            if (Section_ != null)
                pageParameters["parameter_07"] = Section_;
            if (Divison_ != null)
                pageParameters["parameter_08"] = Divison_;



            //DataSet ds;


            var rowsList = new List<Dictionary<string, object?>>();
            var dynamicColumns = new List<TableColumn>();


            // ds = await _mastersServies.GetDataLoadDataSetAsync(spParameters);

            DataSet ds = await requestDataLoad.GetDataLoadDataSetAsync(pageParameters);


            SplitDataSet(ds);

            if (permissionTable is null || permissionTable.Rows.Count == 0)
            {
                TempData["Error"] = "تم رصد دخول غير مصرح به انت لاتملك صلاحية للوصول الى هذه الصفحة";
                return RedirectToAction("Index", "Home");
            }

            string rowIdField = "";
            bool canInsertPERMISSION = false;
            bool canInsertFullAccess = false;
            bool canUpdatePERMISSION = false;
            bool canDeletePERMISSION = false;


            List<OptionItem> permissionsOptions = new();
            List<OptionItem> distributorOptions = new();
            List<OptionItem> UsersOptions = new();
            List<OptionItem> idarasOptions = new();
            List<OptionItem> DeptOptions = new();
            List<OptionItem> secOptions = new();
            List<OptionItem> divOptions = new();
            List<OptionItem> RoleOptions = new();
            List<OptionItem> distributorToGivepermissionOptions = new();
            List<OptionItem> programOptions = new();


            FormConfig form = new();

            try
            {

                // ---------------------- DDLValues ----------------------

                // ---------------------- permissin Type ----------------------

                List<OptionItem> permissinTypeOptions = new()
                {

                    new OptionItem { Value = "1", Text = "مستخدم" },
                    //new OptionItem { Value = "2", Text = "موزع" },
                    //new OptionItem { Value = "3", Text = "دور" },
                    //new OptionItem { Value = "4", Text = "ادارة" },
                    //new OptionItem { Value = "5", Text = "قسم" },

                };


                // Load DDL data once using the request-scoped service.
                // No NationalID: preserve the original GetDDLValues contract.
                DataSet ddlDs = await requestDataLoad
                    .GetDataLoadDataSetAsync(ddlParameters);

                static List<OptionItem> ReadOptions(
                    DataSet source,
                    int tableIndex,
                    string textColumn,
                    string valueColumn)
                {
                    if (tableIndex < 0 ||
                        tableIndex >= source.Tables.Count)
                    {
                        throw new InvalidOperationException(
                            $"DDL table index {tableIndex} not found.");
                    }

                    DataTable table = source.Tables[tableIndex];

                    if (!table.Columns.Contains(textColumn) ||
                        !table.Columns.Contains(valueColumn))
                    {
                        throw new InvalidOperationException(
                            $"DDL columns mismatch at table {tableIndex}.");
                    }

                    var options = new List<OptionItem>();

                    foreach (DataRow row in table.Rows)
                    {
                        string value = row[valueColumn]
                            ?.ToString()?.Trim() ?? "";

                        string text = row[textColumn]
                            ?.ToString()?.Trim() ?? "";

                        if (!string.IsNullOrEmpty(value))
                        {
                            options.Add(new OptionItem
                            {
                                Value = value,
                                Text = text
                            });
                        }
                    }

                    if (options.Count == 0)
                    {
                        options.Add(new OptionItem
                        {
                            Value = "-1",
                            Text = "لاتوجد خيارات"
                        });
                    }

                    return options;
                }

                UsersOptions = ReadOptions(
                    ddlDs,
                    2,
                    "FullName",
                    "userID_");

                distributorOptions = ReadOptions(
                    ddlDs,
                    3,
                    "distributorName_A",
                    "distributorID");

                permissionsOptions = ReadOptions(
                    ddlDs,
                    4,
                    "permissionTypeName_A",
                    "distributorPermissionTypeID");



                idarasOptions = ReadOptions(
                    ddlDs,
                    5,
                    "idaraLongName_A",
                    "idaraID");



                DeptOptions = ReadOptions(
                    ddlDs,
                    6,
                    "deptName_A",
                    "deptID");



                secOptions = ReadOptions(
                    ddlDs,
                    7,
                    "secName_A",
                    "secID");



                divOptions = ReadOptions(
                    ddlDs,
                    8,
                    "divName_A",
                    "divID");

                RoleOptions = ReadOptions(
                    ddlDs,
                    9,
                    "roleName_A",
                    "roleID");

                distributorToGivepermissionOptions = ReadOptions(
                    ddlDs,
                    10,
                    "distributorName_A",
                    "distributorID");

                programOptions = ReadOptions(
                    ddlDs,
                    11,
                    "programName_A",
                    "programID");


                // ----------------------END DDLValues ----------------------

                // Determine which fields should be visible based on SearchID_
                bool showUsers = SearchID_ == "1";
                bool showDistributors = SearchID_ == "2";
                bool showRoles = SearchID_ == "3";
                bool showIdara = SearchID_ == "4";
                bool showDeptFields = SearchID_ == "5";

                form = new FormConfig
                {
                    Fields = new List<FieldConfig>
                {
                    // ========= البيانات الشخصية =========

                        //غيرنا الطريقة خلينا التنفيذ داخل دوال موجودة في ملف sf-form.js   sfToggle(this) sfNav(this)  اسم الدوال
                        // الهدف تسهيل + نختصر الكنترولات

                       new FieldConfig
                            {
                                SectionTitle = "نوع البحث",
                                Name = "permissinType",
                                Type = "select",
                                Select2 = true,
                                Options = permissinTypeOptions,
                                ColCss = "3",
                                Value = SearchID_,
                                Placeholder = "اختر نوع البحث",
                                Icon = "fa fa-user",
                                ToggleGroup = "permSearch", // اسم مجموعة التبديل: أي حقل يحمل نفس القيمة سيتم إخفاؤه/إظهاره 
                                ToggleMap   = "1:Users|2:Distributors|3:Roles|4:Idara|5:Dept,Section,Divison", // خريطة الإظهار حسب قيمة الاختيار: 1=Users | 2=Distributors | 3=Roles | 4=Idara | 5=Dept,Section,Divison
                                NavUrl = "/ControlPanel/Permission",
                                NavKey = "S",
                                OnChangeJs = "sfToggle(this); sfNav(this);"  //الدوال اللي تنفذ
                            },

                          new FieldConfig
                            {
                                Name = "Users",
                                Type = "select",
                                Options = UsersOptions,
                                ColCss = "6",
                                Placeholder = "اختر المستخدم",
                                Icon = "fa fa-user",
                                Value = UserID_,
                                IsHidden = !showUsers,
                                Select2 = true,
                                // ===== بيانات التنقّل (sfNav) =====
                                NavUrl  = "/ControlPanel/Permission",
                                NavKey  = "U",// قيمة الحقل بتروح هنا: U=UserID
                                NavKey2 = "S",
                                NavVal2 = "1",
                                OnChangeJs = "sfNav(this)"
                            },

                          new FieldConfig
                                {
                                    Name = "Distributors",
                                    Type = "select",
                                    Options = distributorToGivepermissionOptions,
                                    ColCss = "3",
                                    Placeholder = "اختر الموزع",
                                    Select2 = true,
                                    Icon = "fa fa-user",
                                    Value = distributorID_,
                                    IsHidden = !showDistributors,
                                    // ===== بيانات التنقّل (sfNav) =====
                                    NavUrl  = "/ControlPanel/Permission",
                                    NavKey  = "di",
                                    NavKey2 = "S",
                                    NavVal2 = "2",
                                    OnChangeJs = "sfNav(this)"
                                },

                         new FieldConfig
                                {
                                    Name = "Roles",
                                    Type = "select",
                                    Options = RoleOptions,
                                    ColCss = "3",
                                    Placeholder = "اختر الدور",
                                    Select2 = true,
                                    Icon = "fa fa-user",
                                    Value = RoleID_,
                                    IsHidden = !showRoles,
                                    // ===== بيانات التنقّل (sfNav) =====
                                    NavUrl  = "/ControlPanel/Permission",
                                    NavKey  = "Ro",        // قيمة الحقل
                                    NavKey2 = "S",
                                    NavVal2 = "3",
                                    OnChangeJs = "sfNav(this)"
                                },

                         new FieldConfig
                                    {
                                        Name = "Idara",
                                        Type = "select",
                                        Options = idarasOptions,
                                        ColCss = "3",
                                        Placeholder = "اختر الادارة",
                                        Select2 = true,
                                        Icon = "fa fa-user",
                                        Value = Idara_,
                                        IsHidden = !showIdara,
                                        // ===== بيانات التنقّل (sfNav) =====
                                        NavUrl  = "/ControlPanel/Permission",
                                        NavKey  = "Ida",      // قيمة الحقل (Idara)
                                        NavKey2 = "S",        // ثابت
                                        NavVal2 = "4",
                                        OnChangeJs = "sfNav(this)"
                                    },

                          new FieldConfig
                                    {
                                        Name = "Dept",
                                        Type = "select",
                                        Options = DeptOptions,
                                        ColCss = "3",
                                        Select2 = true,
                                        Placeholder = "اختر القسم",
                                        Icon = "fa fa-user",
                                        Value = Dept_,
                                        IsHidden = !showDeptFields,
                                        // ===== بيانات التنقّل (sfNav) =====
                                        NavUrl  = "/ControlPanel/Permission",
                                        NavKey  = "Dep",     // قيمة الحقل
                                        NavKey2 = "S",       // ثابت
                                        NavVal2 = "5",
                                        OnChangeJs = "sfNav(this)"
                                    },

                          new FieldConfig
                                    {
                                        Name = "Section",
                                        Type = "select",
                                        Options = secOptions,
                                        ColCss = "3",
                                        Placeholder = "اختر الفرع",
                                        Select2 = true,
                                        Icon = "fa fa-user",
                                        Value = Section_,
                                        IsHidden = !showDeptFields,
                                        DependsOn = "Dept",
                                        DependsUrl = "/crud/DDLFiltered?FK=deptID_FK&textcol=secName_A&ValueCol=secID&PageName=Permission&TableIndex=7",
                                        // ===== بيانات التنقّل (sfNav) =====
                                        NavUrl  = "/ControlPanel/Permission",
                                        NavKey  = "Sec",     // قيمة الفرع من هذا الحقل
                                        NavKey2 = "S",
                                        NavVal2 = "5",       // ثابت
                                        NavKey3   = "Dep",   // باراميتر القسم
                                        NavField3 = "Dept",  // يجيب قيمته من حقل Dept تلقائياً
                                        OnChangeJs = "sfNav(this)"
                                    },

                          new FieldConfig
                                    {
                                        Name = "Divison",
                                        Type = "select",
                                        Options = divOptions,
                                        ColCss = "3",
                                        Placeholder = "اختر الشعبة",
                                        Select2 = true,
                                        Icon = "fa fa-user",
                                        Value = Divison_,
                                        IsHidden = !showDeptFields,
                                        DependsOn = "Section",
                                        DependsUrl = "/crud/DDLFiltered?FK=secID_FK&textcol=divName_A&ValueCol=divID&PageName=Permission&TableIndex=8",
                                        // ===== بيانات التنقّل (sfNav) =====
                                        NavUrl  = "/ControlPanel/Permission",
                                        NavKey  = "Div",      // قيمة الشعبة من هذا الحقل
                                        NavKey2 = "S",
                                        NavVal2 = "5",        // ثابت
                                        NavKey3   = "Dep",    // باراميتر القسم
                                        NavField3 = "Dept",   //  يجيب قيمته من حقل Dept
                                        NavKey4   = "Sec",    // باراميتر الفرع
                                        NavField4 = "Section",// يجيب قيمته من حقل Section
                                        OnChangeJs = "sfNav(this)"
                                    },
                                },
                };

                if (ds != null && ds.Tables.Count > 0 && ds.Tables[0].Rows.Count > 0)
                {
                    // اقرأ الجدول الأول

                    foreach (DataRow row in permissionTable.Rows)
                    {
                        var permissionName = row["permissionTypeName_E"]?.ToString()?.Trim().ToUpper();

                        if (permissionName == "INSERTPERMISSION") canInsertPERMISSION = true;
                        if (permissionName == "UPDATEPERMISSION") canUpdatePERMISSION = true;
                        if (permissionName == "DELETEPERMISSION") canDeletePERMISSION = true;
                        if (permissionName == "INSERTFULLACCESS") canInsertFullAccess = true;
                    }


                    // نبحث عن صلاحيات محددة داخل الجدول



                    if (ds != null && ds.Tables.Count > 0)
                    {

                        // Resolve a correct row id field (case sensitive match to actual DataTable column)
                        rowIdField = "permissionID";
                        var possibleIdNames = new[] { "permissionID", "PermissionID", "Id", "ID" };

                        rowIdField = possibleIdNames.FirstOrDefault(n => dt1.Columns.Contains(n))
                                     ?? dt1.Columns[0].ColumnName;

                        //For change table name to arabic 
                        var headerMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                        {
                            ["permissionID"] = "المعرف",
                            ["menuName_A"] = "اسم الصفحة",
                            ["permissionTypeName_A"] = "الصلاحية",
                            ["permissionStartDate"] = "تاريخ بداية الصلاحية",
                            ["permissionEndDate"] = "تاريخ نهاية الصلاحية",
                            ["permissionNote"] = "ملاحظات"
                        };


                        // build columns from DataTable schema
                        foreach (DataColumn c in dt1.Columns)
                        {
                            string colType = "text";
                            var t = c.DataType;
                            if (t == typeof(bool)) colType = "bool";
                            else if (t == typeof(DateTime)) colType = "date";
                            else if (t == typeof(byte) || t == typeof(short) || t == typeof(int) || t == typeof(long)
                                     || t == typeof(float) || t == typeof(double) || t == typeof(decimal))
                                colType = "number";

                            bool isuserID = c.ColumnName.Equals("userID", StringComparison.OrdinalIgnoreCase);
                            bool isPermissionID = c.ColumnName.Equals("PermissionID", StringComparison.OrdinalIgnoreCase);
                            bool isdistributorID_FK = c.ColumnName.Equals("distributorID_FK", StringComparison.OrdinalIgnoreCase);
                            bool isRoleID_FK = c.ColumnName.Equals("RoleID_FK", StringComparison.OrdinalIgnoreCase);
                            bool isIdaraID_FK = c.ColumnName.Equals("IdaraID_FK", StringComparison.OrdinalIgnoreCase);
                            bool isDSDID_FK = c.ColumnName.Equals("DSDID_FK", StringComparison.OrdinalIgnoreCase);
                            bool isdeptID = c.ColumnName.Equals("deptID", StringComparison.OrdinalIgnoreCase);
                            bool issecID = c.ColumnName.Equals("secID", StringComparison.OrdinalIgnoreCase);
                            bool isdivID = c.ColumnName.Equals("divID", StringComparison.OrdinalIgnoreCase);
                            bool isPermissionRoleID = c.ColumnName.Equals("PermissionRoleID", StringComparison.OrdinalIgnoreCase);
                            bool ismenuName_A = c.ColumnName.Equals("menuName_A", StringComparison.OrdinalIgnoreCase);


                            List<OptionItem> filterOpts = new();
                            if (ismenuName_A)
                            {
                                var field = c.ColumnName;

                                var distinctVals = dt1.AsEnumerable()
                                    .Select(r => (r[field] == DBNull.Value ? "" : r[field]?.ToString())?.Trim())
                                    .Where(s => !string.IsNullOrWhiteSpace(s))
                                    .Distinct()
                                    .OrderBy(s => s)
                                    .ToList();

                                filterOpts = distinctVals
                                    .Select(s => new OptionItem { Value = s!, Text = s! })
                                    .ToList();
                            }


                            dynamicColumns.Add(new TableColumn
                            {
                                Field = c.ColumnName,
                                Label = headerMap.TryGetValue(c.ColumnName, out var label) ? label : c.ColumnName,
                                Type = colType,
                                Sortable = true
                                //if u want to hide any column 
                                ,
                                Visible = !(isuserID || isdistributorID_FK || isRoleID_FK || isIdaraID_FK || isDSDID_FK || isdeptID || issecID || isdivID)
                                ,
                                Filter = (ismenuName_A)
                                    ? new TableColumnFilter
                                    {
                                        Enabled = true,
                                        Type = "select",
                                        Options = filterOpts,
                                    }
                                    : new TableColumnFilter
                                    {
                                        Enabled = false
                                    }
                            });
                        }



                        // build rows (plain dictionaries) so JSON serialization is clean
                        foreach (DataRow r in dt1.Rows)
                        {
                            var dict = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
                            foreach (DataColumn c in dt1.Columns)
                            {
                                var val = r[c];
                                dict[c.ColumnName] = val == DBNull.Value ? null : val;
                            }

                            // Ensure the row id key actually exists with correct casing
                            if (!dict.ContainsKey(rowIdField))
                            {
                                // Try to copy from a differently cased variant
                                if (rowIdField.Equals("permissionID", StringComparison.OrdinalIgnoreCase) &&
                                    dict.TryGetValue("permissionID", out var alt))
                                    dict["permissionID"] = alt;
                                else if (rowIdField.Equals("permissionID", StringComparison.OrdinalIgnoreCase) &&
                                         dict.TryGetValue("permissionID", out var alt2))
                                    dict["permissionID"] = alt2;
                            }

                            // Prefill pXX fields on the row so Edit form (which uses pXX names) loads the selected row values
                            object? Get(string key) => dict.TryGetValue(key, out var v) ? v : null;
                            dict["p01"] = Get("permissionID") ?? Get("permissionID") ?? Get("Id") ?? Get("ID");
                            dict["p02"] = Get("menuName_A");
                            dict["p03"] = Get("permissionTypeName_A");
                            dict["p04"] = Get("permissionStartDate");
                            dict["p05"] = Get("permissionEndDate");
                            dict["p06"] = Get("permissionNote");

                            rowsList.Add(dict);
                        }
                    }


                }
            }
            catch (Exception)
            {
                ViewBag.DataSetError = "حدث خطأ أثناء تحميل البيانات. يرجى المحاولة مرة أخرى.";
            }


            // Local helper: map TableColumn -> FieldConfig


            // Local helper: build Edit1 fields (prefer dataset column for general number or fallback)

            // build dynamic field lists
            // REPLACE Add form fields: hide dataset textboxes and use your own custom inputs

            //ADD
            object? p08Value = Idara_;
            if (SearchID_ == "5")
            {
                p08Value = IdaraId;
            }


            var currentUrl = Request.Path + Request.QueryString;

            var addFields = new List<FieldConfig>
            {

                // keep id hidden first so row id can flow when needed
                new FieldConfig { Name = rowIdField, Type = "hidden" },

                new FieldConfig
                {
                    Name = "p14",
                    Label = "البرنامج",
                    Type = "select",
                    Select2 = true,
                    Options = programOptions,
                    ColCss = "4",
                    Required = true,
                    Placeholder = "اختر البرنامج"
                },

                new FieldConfig
                {
                    Name = "p01",
                    Label = "الصفحة",
                    Type = "select",
                    Select2 = true,
                    Options = new List<OptionItem> { new OptionItem { Value = "-1", Text = "اختر البرنامج أولاً" } },
                    ColCss = "4",
                    Required = true,
                    DependsOn = "p14",
                    DependsUrl = "/crud/DDLFiltered?FK=programID_FK&textcol=menuName_A&ValueCol=distributorID&PageName=Permission&TableIndex=12"
                },

                new FieldConfig
                {
                    Name = "p02",
                    Label = "الصلاحية",
                    Type = "select",
                    Select2 = true,
                    Options = new List<OptionItem> { new OptionItem { Value = "-1", Text = "اختر الصفحة أولاً" } },
                    ColCss = "4",
                    Required = true,
                    DependsOn = "p01",
                    DependsUrl = "/crud/DDLFiltered?FK=distributorID_FK&textcol=permissionTypeName_A&ValueCol=distributorPermissionTypeID&PageName=Permission&TableIndex=4"
                },
                new FieldConfig { Name = "p03", Label = "تاريخ بداية الصلاحية", Type = "date", ColCss = "3", Required = false, Icon = "fa-solid fa-calendar-days" },
                new FieldConfig { Name = "p04", Label = "تاريخ نهاية الصلاحية", Type = "date", ColCss = "3", Required = false,Icon = "fa-solid fa-calendar-days" },
                new FieldConfig { Name = "p05", Label = "ملاحظات", Type = "textarea", ColCss = "6", Required = false },

                  new FieldConfig { Name = "p06",Value=UserID_, Type = "hidden" },
                  new FieldConfig { Name = "p07",Value=RoleID_, Type = "hidden" },

                  new FieldConfig { Name = "p08", Value = p08Value as string, Type = "hidden" },
                  new FieldConfig { Name = "p09",Value=Dept_, Type = "hidden" },
                  new FieldConfig { Name = "p10",Value=Section_, Type = "hidden" },
                  new FieldConfig { Name = "p11",Value=Divison_, Type = "hidden" },
                  new FieldConfig { Name = "p12",Value=distributorID_, Type = "hidden" },
                  new FieldConfig { Name = "p13",Value=SearchID_, Type = "hidden" },
            };



            // Inject required hidden headers for the add (insert) form BEFORE building dsModel:
            addFields.Insert(0, new FieldConfig { Name = "ActionType", Type = "hidden", Value = "INSERTPERMISSION" }); // upper-case
            addFields.Insert(0, new FieldConfig { Name = "pageName_", Type = "hidden", Value = PageName });



            // Optional: help the generic endpoint know where to go back

            addFields.Insert(0, new FieldConfig { Name = "redirectUrl", Type = "hidden", Value = currentUrl });
            addFields.Insert(0, new FieldConfig { Name = "redirectAction", Type = "hidden", Value = PageName });
            addFields.Insert(0, new FieldConfig { Name = "redirectController", Type = "hidden", Value = ControllerName });
            addFields.Insert(0, new FieldConfig { Name = "UserID_", Type = "hidden", Value = UserID_ });




            var addFields1 = new List<FieldConfig>
            {
                // keep id hidden first so row id can flow when needed
                new FieldConfig { Name = rowIdField, Type = "hidden" },

                // your custom textboxes
                new FieldConfig
                {
                    Name = "p01",
                    Label = "الموزع",
                    Type = "select",
                    Select2=true,
                    Options = distributorOptions,
                    ColCss = "6",
                    Required = true
                },

                new FieldConfig { Name = "p02", Label = "تاريخ بداية الصلاحية", Type = "date", ColCss = "3", Required = false,Icon = "fa-solid fa-calendar-days" },
                new FieldConfig { Name = "p03", Label = "تاريخ نهاية الصلاحية", Type = "date", ColCss = "3", Required = false,Icon = "fa-solid fa-calendar-days" },
                new FieldConfig { Name = "p04", Label = "ملاحظات", Type = "textarea", ColCss = "6", Required = false },

                  new FieldConfig { Name = "p05",Value=UserID_, Type = "hidden" },
                  new FieldConfig { Name = "p06",Value=RoleID_, Type = "hidden" },

                  new FieldConfig { Name = "p07", Value = p08Value as string, Type = "hidden" },
                  new FieldConfig { Name = "p08",Value=Dept_, Type = "hidden" },
                  new FieldConfig { Name = "p09",Value=Section_, Type = "hidden" },
                  new FieldConfig { Name = "p10",Value=Divison_, Type = "hidden" },
                  new FieldConfig { Name = "p11",Value=distributorID_, Type = "hidden" },
                  new FieldConfig { Name = "p12",Value=SearchID_, Type = "hidden" },
            };



            // Inject required hidden headers for the add (insert) form BEFORE building dsModel:
            addFields1.Insert(0, new FieldConfig { Name = "ActionType", Type = "hidden", Value = "INSERTFULLACCESS" }); // upper-case
            addFields1.Insert(0, new FieldConfig { Name = "pageName_", Type = "hidden", Value = PageName });



            // Optional: help the generic endpoint know where to go back
            addFields1.Insert(0, new FieldConfig { Name = "redirectAction", Type = "hidden", Value = PageName });
            addFields1.Insert(0, new FieldConfig { Name = "redirectController", Type = "hidden", Value = ControllerName });
            addFields1.Insert(0, new FieldConfig { Name = "redirectUrl", Type = "hidden", Value = currentUrl });
            addFields1.Insert(0, new FieldConfig { Name = "UserID_", Type = "hidden", Value = UserID_ });





            var updateFields = new List<FieldConfig>
            {

                new FieldConfig { Name = "redirectAction",      Type = "hidden", Value = PageName },
                new FieldConfig { Name = "redirectController",  Type = "hidden", Value = ControllerName },
                new FieldConfig { Name = "redirectUrl",  Type = "hidden", Value = currentUrl },
                new FieldConfig { Name = "pageName_",           Type = "hidden", Value = PageName },
                new FieldConfig { Name = "ActionType",          Type = "hidden", Value = "UPDATEPERMISSION" },
                new FieldConfig { Name = rowIdField,            Type = "hidden" },

                new FieldConfig { Name = "p01", Label = "المعرف",             Type = "hidden", Readonly = true, ColCss = "3" },
                new FieldConfig { Name = "p02", Label = "اسم الصفحة",         Type = "hidden", Required = true,  ColCss = "3" },
                new FieldConfig { Name = "p03", Label = "الصلاحية", Type = "hidden",   ColCss = "3", TextMode = "arabic" },
                // new FieldConfig
                //{
                //    Name = "p02",
                //    Label = "الموزع",
                //    Type = "select",
                //    Options = distributorOptions,
                //    ColCss = "3",
                //    Required = true,
                //},

                //new FieldConfig
                //{
                //    Name = "p03",
                //    Label = "الصلاحية",
                //    Type = "select",
                //    Options = new List<OptionItem> { new OptionItem { Value = "-1", Text = "اختر الموزع أولاً"     } }, //       Initial empty state
                //    ColCss = "3",
                //    Required = true,
                //    DependsOn = "p02",
                //    DependsUrl = "/crud/DDLFiltered?FK=distributorID_FK&textcol=permissionTypeName_A&ValueCol=distributorPermissionTypeID&PageName=Permission&TableIndex=4"
                //},
                new FieldConfig { Name = "p04", Label = "تاريخ بداية الصلاحية", Type = "date", Required = false, ColCss = "3",Icon = "fa-solid fa-calendar-days"},
                 new FieldConfig { Name = "p05", Label = "تاريخ نهاية الصلاحية", Type = "date", Required = false, ColCss = "3",Icon = "fa-solid fa-calendar-days" },
                new FieldConfig { Name = "p06", Label = "ملاحظات",            Type = "textarea",   ColCss = "6" }
            };


            // Delete fields: show confirmation as a label (not textbox) and show ID as label while still posting p01
            var deleteFields = new List<FieldConfig>
            {

                new FieldConfig { Name = "pageName_",          Type = "hidden", Value = PageName },
                new FieldConfig { Name = "ActionType",         Type = "hidden", Value = "DELETEPERMISSION" },

                new FieldConfig { Name = "redirectUrl",     Type = "hidden", Value = currentUrl },
                new FieldConfig { Name = "redirectAction",     Type = "hidden", Value = PageName },
                new FieldConfig { Name = "redirectController", Type = "hidden", Value = ControllerName },
                new FieldConfig { Name = "UserID_", Type = "hidden", Value = UserID_ },



                // selection context
                new FieldConfig { Name = rowIdField, Type = "hidden" },

                // hidden p01 actually posted to SP
                new FieldConfig { Name = "p01", Type = "hidden", MirrorName = "permissionID" }
            };


            //bool hasRows = dt1 is not null && dt1.Rows.Count > 0 && rowsList.Count > 0;

            ViewBag.HideTable = false;
            //string.IsNullOrWhiteSpace(UserID_);

            // then create dsModel (snippet shows toolbar parts that use the dynamic lists)
            var dsModel = new SmartTableDsModel
            {
                Columns = dynamicColumns,
                Rows = rowsList,
                RowIdField = rowIdField,
                PageSize = 10,
                PageSizes = new List<int> { 10, 25, 50, 100 },
                QuickSearchFields = dynamicColumns.Select(c => c.Field).Take(4).ToList(),
                Searchable = true,
                AllowExport = true,
                PageTitle = "إدارة الصلاحيات",
                PanelTitle = "إدارة الصلاحيات ",
                ShowFilter = true,
                FilterRow = true,
                FilterDebounce = 250,

                Toolbar = new TableToolbarConfig
                {
                    ShowRefresh = false,
                    ShowColumns = true,
                    ShowExportCsv = false,
                    ShowExportExcel = false,
                    ShowAdd = canInsertPERMISSION,
                    ShowAdd1 = canInsertFullAccess,
                    ShowEdit = canUpdatePERMISSION,
                    ShowDelete = canDeletePERMISSION,
                    ShowBulkDelete = false,

                    Add = new TableAction
                    {
                        Label = "إضافة صلاحية",
                        Icon = "fa fa-plus",
                        Color = "success",
                        OpenModal = true,
                        ModalTitle = "إضافة صلاحية جديدة",
                        OpenForm = new FormConfig
                        {
                            FormId = "InsertForm",
                            Title = "بيانات الموظف الجديد",
                            Method = "post",
                            ActionUrl = "/crud/insert",
                            Fields = addFields,
                            Buttons = new List<FormButtonConfig>
                            {
                                new FormButtonConfig { Text = "حفظ", Type = "submit", Color = "success" /*Icon = "fa fa-save"*/ },
                                new FormButtonConfig { Text = "إلغاء", Type = "button", Color = "secondary", /*Icon = "fa fa-times",*/ OnClickJs = "this.closest('.sf-modal').__x.$data.closeModal();" },

                            }
                        }
                    },

                    Add1 = new TableAction
                    {
                        Label = "إضافة وصول كامل",
                        Icon = "fa fa-plus",
                        Color = "success",
                        OpenModal = true,
                        ModalTitle = "إضافة وصول كامل",
                        OpenForm = new FormConfig
                        {
                            FormId = "InsertBackageForm",
                            Title = "إضافة وصول كامل",
                            Method = "post",
                            ActionUrl = "/crud/insert",
                            Fields = addFields1,
                            Buttons = new List<FormButtonConfig>
                            {
                                new FormButtonConfig { Text = "حفظ", Type = "submit", Color = "success" /*Icon = "fa fa-save"*/ },
                                new FormButtonConfig { Text = "إلغاء", Type = "button", Color = "secondary", /*Icon = "fa fa-times",*/ OnClickJs = "this.closest('.sf-modal').__x.$data.closeModal();" },

                            }
                        }
                    },

                    // Edit: opens populated form for single selection and saves via SP
                    Edit = new TableAction
                    {
                        Label = "تعديل صلاحية",
                        Icon = "fa fa-pen-to-square",
                        Color = "info",
                        IsEdit = true,
                        OpenModal = true,
                        ModalTitle = "تعديل بيانات الصلاحية",
                        //ModalMessage = "بسم الله الرحمن الرحيم",
                        OpenForm = new FormConfig
                        {
                            FormId = "employeeEditForm",
                            Title = "تعديل بيانات الصلاحية",
                            Method = "post",
                            ActionUrl = "/crud/update",
                            SubmitText = "حفظ التعديلات",
                            CancelText = "إلغاء",
                            Fields = updateFields
                        },
                        RequireSelection = true,
                        MinSelection = 1,
                        MaxSelection = 1


                    },

                    Delete = new TableAction
                    {
                        Label = "ايقاف صلاحية",
                        Icon = "fa fa-trash",
                        Color = "danger",
                        IsEdit = true,
                        OpenModal = true,
                        //ModalTitle = "رسالة تحذيرية",
                        ModalTitle = "<i class='fa fa-exclamation-triangle text-red-600 text-xl mr-2'></i> تحذير",
                        ModalMessage = "هل أنت متأكد من حذف هذا الصلاحية؟",
                        OpenForm = new FormConfig
                        {
                            FormId = "employeeDeleteForm",
                            Title = "تأكيد حذف الصلاحية",
                            Method = "post",
                            ActionUrl = "/crud/delete",
                            Buttons = new List<FormButtonConfig>
                            {
                                new FormButtonConfig { Text = "حذف", Type = "submit", Color = "danger", Icon = "fa fa-save" },
                                new FormButtonConfig { Text = "إلغاء", Type = "button", Color = "secondary", Icon = "fa fa-times", OnClickJs = "this.closest('.sf-modal').__x.$data.closeModal();" }
                            },
                            Fields = deleteFields
                        },
                        RequireSelection = true,
                        MinSelection = 1,
                        MaxSelection = 1
                    },
                }
            };

            var vm = new SmartPageViewModel
            {
                PageTitle = dsModel.PageTitle,
                PanelTitle = dsModel.PanelTitle,
                PanelIcon = "fa-user-shield",
                Form = form,
                //TableDS = dsModel
                TableDS = ready ? dsModel : null

            };

            return View("Permission/Permission", vm);
        }
    }
}
