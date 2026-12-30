/*
    مزامنة SLA الإنجاز (slaTypeCode = RESOLUTION) لتذكرة واحدة مع حالتها الحالية.
    يُستدعى من Tickets.TicketSP بعد كل إجراء، ومن Scripts/Tickets_SLA.sql للتذاكر القائمة.

    - المدة المستهدفة: operationalCompletionTargetMinutes من ServiceSLAPolicy حسب خدمة التذكرة وأولويتها.
      إذا لم توجد سياسة لهذه الأولوية تُستخدم سياسة الأولوية الافتراضية للخدمة.
      المدة تُثبَّت عند بدء SLA ولا تتغير إلا بتغيير أولوية التذكرة (@recalculateTarget = 1).
    - الوقت المنقضي = من إنشاء التذكرة حتى الآن، ناقص فترات الإيقاف (slaPauseFlag = 1)
      وناقص الفترات التي كانت فيها التذكرة منتهية (RESOLVED / CLOSED / REJECTED) قبل إعادة فتحها.
      الفترات المتداخلة تُحسب مرة واحدة.
    - لا يُرجع أي نتائج، لأن Masters_CRUD يستقبل نتيجة TicketSP بـ INSERT ... EXEC.
*/
CREATE   PROCEDURE [Tickets].[TicketSLASync]
(
      @ticketID          BIGINT
    , @recalculateTarget BIT           = 0
    , @performerUserID   INT           = NULL
    , @entryData         NVARCHAR(20)  = NULL
    , @hostName          NVARCHAR(200) = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @idaraID INT, @serviceID BIGINT, @priorityID INT, @startDate DATETIME, @finishDate DATETIME, @isFinished BIT;

    -- القفل يمنع إنشاء صفّي SLA لنفس التذكرة عند تزامن إجراءين.
    SELECT @idaraID = t.[idaraID_FK]
         , @serviceID = t.[serviceID_FK]
         , @priorityID = t.[effectivePriorityID_FK]
         , @startDate = t.[entryDate]
         , @finishDate = COALESCE(t.[operationalResolutionDate], t.[finalClosureDate])
         , @isFinished = CASE WHEN s.[ticketStatusCode] IN (N'RESOLVED', N'CLOSED', N'REJECTED') THEN 1 ELSE 0 END
    FROM [Tickets].[Ticket] t WITH (UPDLOCK, HOLDLOCK)
    INNER JOIN [Tickets].[TicketStatus] s ON s.[ticketStatusID] = t.[ticketStatusID_FK]
    WHERE t.[ticketID] = @ticketID AND t.[ticketActive] = 1;

    IF @startDate IS NULL RETURN;

    DECLARE @now DATETIME = GETDATE();
    DECLARE @slaID BIGINT, @target INT, @oldState NVARCHAR(20), @newTarget INT;

    SELECT TOP 1
           @slaID = [ticketSLAID]
         , @target = [targetMinutes]
         , @oldState = CASE WHEN [slaCompletionDate] IS NOT NULL THEN N'COMPLETED'
                            WHEN [slaStopDate] IS NOT NULL THEN N'PAUSED'
                            ELSE N'RUNNING' END
    FROM [Tickets].[TicketSLA]
    WHERE [ticketID_FK] = @ticketID AND [slaTypeCode] = N'RESOLUTION' AND [ticketSLAActive] = 1
    ORDER BY [ticketSLAID] DESC;

    IF @slaID IS NULL OR @recalculateTarget = 1
    BEGIN
        SELECT TOP 1 @newTarget = p.[operationalCompletionTargetMinutes]
        FROM [Tickets].[ServiceSLAPolicy] p
        INNER JOIN [Tickets].[Service] s ON s.[serviceID] = p.[serviceID_FK]
        WHERE p.[serviceID_FK] = @serviceID
          AND p.[idaraID_FK] = @idaraID
          AND p.[slaPolicyActive] = 1
          AND p.[operationalCompletionTargetMinutes] > 0
          AND (p.[effectiveFrom] IS NULL OR p.[effectiveFrom] <= @now)
          AND (p.[effectiveTo] IS NULL OR p.[effectiveTo] > @now)
          AND (p.[priorityID_FK] = @priorityID OR p.[priorityID_FK] = s.[defaultPriorityID_FK])
        ORDER BY CASE WHEN p.[priorityID_FK] = @priorityID THEN 0 ELSE 1 END, p.[serviceSLAPolicyID] DESC;
    END

    -- لا توجد سياسة لهذه الخدمة: التذكرة بدون SLA.
    IF @slaID IS NULL AND @newTarget IS NULL RETURN;

    DECLARE @isPaused BIT = CASE WHEN EXISTS (
        SELECT 1 FROM [Tickets].[TicketPauseSession]
        WHERE [ticketID_FK] = @ticketID AND [slaPauseFlag] = 1
          AND [pauseEnd] IS NULL AND [ticketPauseSessionActive] = 1) THEN 1 ELSE 0 END;

    DECLARE @stopped TABLE ([id] INT IDENTITY(1, 1) PRIMARY KEY, [startAt] DATETIME NOT NULL, [endAt] DATETIME NOT NULL);

    INSERT INTO @stopped ([startAt], [endAt])
    SELECT x.[startAt], x.[endAt]
    FROM (
        SELECT ps.[pauseStart] AS [startAt]
             , COALESCE(ps.[pauseEnd], CASE WHEN ps.[ticketPauseSessionActive] = 1 THEN @now ELSE ps.[pauseStart] END) AS [endAt]
        FROM [Tickets].[TicketPauseSession] ps
        WHERE ps.[ticketID_FK] = @ticketID AND ps.[slaPauseFlag] = 1

        UNION ALL
        -- من انتهاء التذكرة حتى الحالة التالية في السجل (إعادة فتح أو إرجاع من الجودة).
        SELECT h.[actionDate], COALESCE(h.[nextDate], CASE WHEN @isFinished = 1 THEN @now ELSE h.[actionDate] END)
        FROM (
            SELECT th.[actionDate], th.[newStatusID_FK]
                 , LEAD(th.[actionDate]) OVER (ORDER BY th.[ticketHistoryID]) AS [nextDate]
            FROM [Tickets].[TicketHistory] th
            WHERE th.[ticketID_FK] = @ticketID AND th.[newStatusID_FK] IS NOT NULL
        ) h
        INNER JOIN [Tickets].[TicketStatus] st ON st.[ticketStatusID] = h.[newStatusID_FK]
        WHERE st.[ticketStatusCode] IN (N'RESOLVED', N'CLOSED', N'REJECTED')

        UNION ALL
        -- تذاكر منتهية قديمة قد لا يحتوي سجلها على تغيّر الحالة.
        SELECT @finishDate, @now WHERE @isFinished = 1 AND @finishDate IS NOT NULL
    ) x
    WHERE x.[endAt] > x.[startAt];

    -- مجموع الفترات بعد دمج المتداخل منها، ومحصورة بعد إنشاء التذكرة.
    DECLARE @stoppedSeconds BIGINT, @stoppedSince DATETIME;
    SELECT @stoppedSeconds = SUM(CASE WHEN m.[endAt] > m.[fromAt] THEN CAST(DATEDIFF(SECOND, m.[fromAt], m.[endAt]) AS BIGINT) ELSE 0 END)
    FROM (
        SELECT i.[endAt]
             , (SELECT MAX(v.[d]) FROM (VALUES (i.[startAt]), (@startDate), (ISNULL(i.[previousEnd], i.[startAt]))) v([d])) AS [fromAt]
        FROM (
            SELECT [startAt], [endAt]
                 , MAX([endAt]) OVER (ORDER BY [startAt], [id] ROWS BETWEEN UNBOUNDED PRECEDING AND 1 PRECEDING) AS [previousEnd]
            FROM @stopped
        ) i
    ) m;

    SELECT @stoppedSince = MIN([startAt]) FROM @stopped WHERE [endAt] = @now;

    DECLARE @elapsed INT = (CAST(DATEDIFF(SECOND, @startDate, @now) AS BIGINT) - ISNULL(@stoppedSeconds, 0)) / 60;
    IF @elapsed < 0 SET @elapsed = 0;

    DECLARE @newState NVARCHAR(20) = CASE WHEN @isFinished = 1 THEN N'COMPLETED' WHEN @isPaused = 1 THEN N'PAUSED' ELSE N'RUNNING' END;
    DECLARE @isNew BIT = 0;

    IF @slaID IS NULL
    BEGIN
        INSERT INTO [Tickets].[TicketSLA]
        ( [ticketID_FK], [idaraID_FK], [slaTypeCode], [targetMinutes], [slaStartDate], [ticketSLAActive], [entryData], [hostName] )
        VALUES
        ( @ticketID, @idaraID, N'RESOLUTION', @newTarget, @startDate, 1, @entryData, @hostName );

        SELECT @slaID = SCOPE_IDENTITY(), @target = @newTarget, @oldState = N'RUNNING', @isNew = 1;
    END

    UPDATE [Tickets].[TicketSLA]
    SET [targetMinutes] = COALESCE(@newTarget, @target)
      , [elapsedMinutes] = @elapsed
      , [remainingMinutes] = COALESCE(@newTarget, @target) - @elapsed
      , [isBreached] = CASE WHEN @elapsed > COALESCE(@newTarget, @target) THEN 1 ELSE 0 END
      , [slaStopDate] = CASE WHEN @newState = N'RUNNING' THEN NULL
                             WHEN @newState = @oldState THEN [slaStopDate]
                             ELSE COALESCE(@stoppedSince, @now) END
      , [slaCompletionDate] = CASE WHEN @newState = N'COMPLETED' THEN COALESCE([slaCompletionDate], @finishDate, @now) END
      , [lastCalculatedDate] = @now
      , [entryData] = @entryData
      , [hostName] = @hostName
    WHERE [ticketSLAID] = @slaID;

    INSERT INTO [Tickets].[TicketSLAHistory]
    ( [ticketSLAID_FK], [idaraID_FK], [slaEventType], [eventDate], [notes], [performerUserID], [entryData], [hostName] )
    SELECT @slaID, @idaraID, e.[slaEventType], @now, e.[notes], @performerUserID, @entryData, @hostName
    FROM (
        SELECT 1 AS [seq], N'STARTED' AS [slaEventType], CONCAT(N'targetMinutes=', @newTarget) AS [notes] WHERE @isNew = 1
        UNION ALL
        SELECT 2, N'TARGET_CHANGED', CONCAT(N'targetMinutes=', @target, N'->', @newTarget) WHERE @isNew = 0 AND @newTarget <> @target
        UNION ALL
        SELECT 3, CASE WHEN @newState <> N'RUNNING' THEN @newState
                       WHEN @oldState = N'COMPLETED' THEN N'REOPENED'
                       ELSE N'RESUMED' END
             , CONCAT(N'elapsedMinutes=', @elapsed)
        WHERE @newState <> @oldState
    ) e
    ORDER BY e.[seq];
END

GO
