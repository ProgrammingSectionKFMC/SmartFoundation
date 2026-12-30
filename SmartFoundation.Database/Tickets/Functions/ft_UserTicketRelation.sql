
/*
    علاقة مستخدم بتذكرة، صف واحد دائمًا (كل القيم 0 إذا لم توجد التذكرة).
      isAssignee               مسندة إليه (أي واحد من المسند إليهم)
      isInUnit                 عضو في صف التوزيع أو خط الجهة الحالية، أو التذكرة لم توجَّه بعد (نفس شرط تعديل 04 في TicketSP)
      isRequester              مقدم الطلب أو من سجّل التذكرة
      isExecutor               بدأ العمل عليها أو حلّها سابقًا
      isAskedForClarification  عليه أو على جهته طلب توضيح مفتوح (نفس شرط isClarificationForMyUnit في TicketListDL)
*/
CREATE   FUNCTION [Tickets].[ft_UserTicketRelation]
(
      @ticketID BIGINT
    , @userID   INT
)
RETURNS TABLE
AS
RETURN
(
    WITH [mine] AS
    (
        SELECT d.[distributorID], d.[DSDID_FK]
        FROM dbo.[UserDistributor] ud
        INNER JOIN dbo.[Distributor] d ON d.[distributorID] = ud.[distributorID_FK]
        WHERE ud.[userID_FK] = @userID
          AND ISNULL(ud.[UDActive], 1) = 1
          AND (ud.[UDStartDate] IS NULL OR CAST(ud.[UDStartDate] AS date) <= CAST(GETDATE() AS date))
          AND (ud.[UDEndDate] IS NULL OR CAST(ud.[UDEndDate] AS date) >= CAST(GETDATE() AS date))
          AND ISNULL(d.[distributorActive], 1) = 1
    )
    SELECT
          CAST(CASE WHEN EXISTS (SELECT 1 FROM [Tickets].[V_TicketAssignee] a
                                 WHERE a.[ticketID_FK] = @ticketID AND a.[userID_FK] = @userID)
               THEN 1 ELSE 0 END AS BIT) AS [isAssignee]
        , CAST(CASE WHEN EXISTS (
                SELECT 1 FROM [Tickets].[Ticket] t
                WHERE t.[ticketID] = @ticketID
                  AND (   (t.[currentQueueDistributorID_FK] IS NULL AND t.[currentDSDID_FK] IS NULL)
                       OR EXISTS (SELECT 1 FROM [mine] m WHERE m.[distributorID] = t.[currentQueueDistributorID_FK])
                       OR EXISTS (SELECT 1 FROM [Tickets].[ft_UnitLine](t.[currentDSDID_FK]) ul
                                  INNER JOIN [mine] m ON m.[DSDID_FK] = ul.[DSDID])))
               THEN 1 ELSE 0 END AS BIT) AS [isInUnit]
        , CAST(CASE WHEN EXISTS (SELECT 1 FROM [Tickets].[Ticket] t
                                 WHERE t.[ticketID] = @ticketID AND t.[requesterUserID_FK] = @userID)
                      OR EXISTS (SELECT 1 FROM [Tickets].[TicketHistory] h
                                 WHERE h.[ticketID_FK] = @ticketID AND h.[actionTypeCode] = N'CREATED'
                                   AND COALESCE(h.[performerUserID], TRY_CAST(h.[entryData] AS INT)) = @userID)
               THEN 1 ELSE 0 END AS BIT) AS [isRequester]
        , CAST(CASE WHEN EXISTS (SELECT 1 FROM [Tickets].[TicketHistory] h
                                 WHERE h.[ticketID_FK] = @ticketID AND h.[actionTypeCode] IN (N'STARTED', N'RESOLVED')
                                   AND h.[performerUserID] = @userID)
               THEN 1 ELSE 0 END AS BIT) AS [isExecutor]
        , CAST(CASE WHEN EXISTS (
                SELECT 1 FROM [Tickets].[ClarificationRequest] cr
                WHERE cr.[ticketID_FK] = @ticketID
                  AND cr.[clarificationStatus] = N'OPEN'
                  AND ISNULL(cr.[clarificationActive], 1) = 1
                  AND (cr.[requestedFromUserID] = @userID
                       OR EXISTS (SELECT 1 FROM [Tickets].[ft_UnitLine](cr.[requestedFromDSDID_FK]) ul
                                  INNER JOIN [mine] m ON m.[DSDID_FK] = ul.[DSDID])))
               THEN 1 ELSE 0 END AS BIT) AS [isAskedForClarification]
);

GO
