
/*
    كل الموظفين المسندة إليهم التذكرة، صف لكل موظف.
    الأول محفوظ في Ticket.assignedUserID_FK والبقية في TicketCoAssignee، وكلهم متساوون في تنفيذ العمل.
    إذا كانت assignedUserID_FK فارغة فالتذكرة غير مسندة لأحد.
*/
CREATE   VIEW [Tickets].[V_TicketAssignee]
AS
SELECT
      t.[ticketID] AS [ticketID_FK]
    , t.[assignedUserID_FK] AS [userID_FK]
    , CAST(1 AS BIT) AS [isFirst]
FROM [Tickets].[Ticket] t
WHERE t.[assignedUserID_FK] IS NOT NULL
UNION ALL
SELECT
      c.[ticketID_FK]
    , c.[userID_FK]
    , CAST(0 AS BIT)
FROM [Tickets].[TicketCoAssignee] c
INNER JOIN [Tickets].[Ticket] t ON t.[ticketID] = c.[ticketID_FK]
WHERE c.[ticketCoAssigneeActive] = 1
  AND c.[userID_FK] <> t.[assignedUserID_FK];

GO
