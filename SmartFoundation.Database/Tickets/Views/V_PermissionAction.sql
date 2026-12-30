

/*
    صلاحيات التذاكر الست وما تفتحه كل واحدة من إجراءات.
    تُمنح الصلاحية (groupName) من شاشة الصلاحيات، وتفتحها dbo.ft_UserPagePermissions إلى أسماء الإجراءات
    (actionName) التي تفحصها الصفحات و Masters_CRUD. لتغيير توزيع إجراء يكفي تعديل هذه القائمة.

    الصلاحية تحدد نوع العمل فقط، و Tickets.TicketSP يحدد على أي تذكرة (المسند إليه، جهة التذكرة، مقدم الطلب).
    RESPOND_CLARIFICATION يأتي مع أي صلاحية على قائمة التذاكر، ولا يُقبل إلا من الموظف أو الجهة المطلوب منها التوضيح.
*/
CREATE   VIEW [Tickets].[V_PermissionAction]
AS
SELECT x.[menuName_E], x.[groupName], x.[actionName]
FROM (VALUES
    -- رفع التذاكر
      (N'TicketList', N'TICKETS_CREATE', N'ACCESS')
    , (N'TicketList', N'TICKETS_CREATE', N'SELECT')
    , (N'TicketList', N'TICKETS_CREATE', N'INSERT_TICKET')
    , (N'TicketList', N'TICKETS_CREATE', N'UPLOAD_ATTACHMENT')
    , (N'TicketList', N'TICKETS_CREATE', N'RESPOND_CLARIFICATION')
    -- تنفيذ العمل
    , (N'TicketList', N'TICKETS_WORK', N'ACCESS')
    , (N'TicketList', N'TICKETS_WORK', N'SELECT')
    , (N'TicketList', N'TICKETS_WORK', N'START_WORK')
    , (N'TicketList', N'TICKETS_WORK', N'RESOLVE_TICKET')
    , (N'TicketList', N'TICKETS_WORK', N'PAUSE_TICKET')
    , (N'TicketList', N'TICKETS_WORK', N'RESUME_TICKET')
    , (N'TicketList', N'TICKETS_WORK', N'REQUEST_CLARIFICATION')
    , (N'TicketList', N'TICKETS_WORK', N'RAISE_ARBITRATION')
    , (N'TicketList', N'TICKETS_WORK', N'CREATE_CHILD_TICKET')
    , (N'TicketList', N'TICKETS_WORK', N'UPLOAD_ATTACHMENT')
    , (N'TicketList', N'TICKETS_WORK', N'RESPOND_CLARIFICATION')
    -- الإشراف
    , (N'TicketList', N'TICKETS_SUPERVISE', N'ACCESS')
    , (N'TicketList', N'TICKETS_SUPERVISE', N'SELECT')
    , (N'TicketList', N'TICKETS_SUPERVISE', N'ROUTE_TICKET')
    , (N'TicketList', N'TICKETS_SUPERVISE', N'ASSIGN_TICKET')
    , (N'TicketList', N'TICKETS_SUPERVISE', N'REASSIGN_TICKET')
    , (N'TicketList', N'TICKETS_SUPERVISE', N'UPDATE_PRIORITY')
    , (N'TicketList', N'TICKETS_SUPERVISE', N'REJECT_TICKET')
    , (N'TicketList', N'TICKETS_SUPERVISE', N'REOPEN_TICKET')
    , (N'TicketList', N'TICKETS_SUPERVISE', N'CLOSE_TICKET')
    , (N'TicketList', N'TICKETS_SUPERVISE', N'REQUEST_CLARIFICATION')
    , (N'TicketList', N'TICKETS_SUPERVISE', N'UPLOAD_ATTACHMENT')
    , (N'TicketList', N'TICKETS_SUPERVISE', N'RESPOND_CLARIFICATION')
    -- مراجعة الجودة
    , (N'TicketList', N'TICKETS_QUALITY', N'ACCESS')
    , (N'TicketList', N'TICKETS_QUALITY', N'SELECT')
    , (N'TicketList', N'TICKETS_QUALITY', N'SUBMIT_QUALITY_REVIEW')
    , (N'TicketList', N'TICKETS_QUALITY', N'FINALIZE_QUALITY_REVIEW')
    , (N'TicketList', N'TICKETS_QUALITY', N'RESPOND_CLARIFICATION')
    -- قرار التحكيم
    , (N'TicketAdmin', N'TICKETS_ARBITRATE', N'ACCESS')
    , (N'TicketAdmin', N'TICKETS_ARBITRATE', N'DECIDE_ARBITRATION')
    , (N'TicketAdmin', N'TICKETS_ARBITRATE', N'CANCEL_ARBITRATION')
    -- إعدادات التذاكر
    , (N'TicketAdmin', N'TICKETS_SETTINGS', N'ACCESS')
    , (N'TicketAdmin', N'TICKETS_SETTINGS', N'INSERTSERVICE')
    , (N'TicketAdmin', N'TICKETS_SETTINGS', N'UPDATESERVICE')
    , (N'TicketAdmin', N'TICKETS_SETTINGS', N'DELETESERVICE')
    , (N'TicketAdmin', N'TICKETS_SETTINGS', N'MANAGESLAPOLICIES')
    , (N'TicketAdmin', N'TICKETS_SETTINGS', N'INSERTTICKETCLASS')
    , (N'TicketAdmin', N'TICKETS_SETTINGS', N'UPDATETICKETCLASS')
    , (N'TicketAdmin', N'TICKETS_SETTINGS', N'DELETETICKETCLASS')
    , (N'TicketAdmin', N'TICKETS_SETTINGS', N'INSERTPRIORITY')
    , (N'TicketAdmin', N'TICKETS_SETTINGS', N'UPDATEPRIORITY')
    , (N'TicketAdmin', N'TICKETS_SETTINGS', N'DELETEPRIORITY')
    , (N'TicketAdmin', N'TICKETS_SETTINGS', N'INSERTTICKETSTATUS')
    , (N'TicketAdmin', N'TICKETS_SETTINGS', N'UPDATETICKETSTATUS')
    , (N'TicketAdmin', N'TICKETS_SETTINGS', N'DELETETICKETSTATUS')
    , (N'TicketAdmin', N'TICKETS_SETTINGS', N'INSERTPAUSEREASON')
    , (N'TicketAdmin', N'TICKETS_SETTINGS', N'UPDATEPAUSEREASON')
    , (N'TicketAdmin', N'TICKETS_SETTINGS', N'DELETEPAUSEREASON')
    , (N'TicketAdmin', N'TICKETS_SETTINGS', N'INSERTARBITRATIONREASON')
    , (N'TicketAdmin', N'TICKETS_SETTINGS', N'UPDATEARBITRATIONREASON')
    , (N'TicketAdmin', N'TICKETS_SETTINGS', N'DELETEARBITRATIONREASON')
    , (N'TicketAdmin', N'TICKETS_SETTINGS', N'INSERTQUALITYREVIEWRESULT')
    , (N'TicketAdmin', N'TICKETS_SETTINGS', N'UPDATEQUALITYREVIEWRESULT')
    , (N'TicketAdmin', N'TICKETS_SETTINGS', N'DELETEQUALITYREVIEWRESULT')
) AS x ([menuName_E], [groupName], [actionName]);

GO
