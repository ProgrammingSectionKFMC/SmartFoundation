/*
    القيم الحية لـ SLA التذكرة.
    الجدول TicketSLA يُحدَّث مع كل إجراء على التذكرة (Tickets.TicketSLASync)، وبين إجراءين
    لا يتغير إلا مرور الوقت، لذلك يُضاف هنا الوقت المنقضي منذ آخر حساب إذا كان العداد يعمل
    (slaStopDate فارغ). لا حاجة إلى job دوري.
*/
CREATE   VIEW [Tickets].[V_TicketSLA]
AS
SELECT
      sla.[ticketSLAID]
    , sla.[ticketID_FK]
    , sla.[idaraID_FK]
    , sla.[slaTypeCode]
    , sla.[targetMinutes]
    , live.[elapsedMinutes]
    , sla.[targetMinutes] - live.[elapsedMinutes] AS [remainingMinutes]
    , CAST(CASE WHEN live.[elapsedMinutes] > sla.[targetMinutes] THEN 1 ELSE 0 END AS BIT) AS [isBreached]
    , CASE
        WHEN sla.[slaCompletionDate] IS NOT NULL THEN N'COMPLETED'
        WHEN sla.[slaStopDate] IS NOT NULL THEN N'PAUSED'
        ELSE N'RUNNING'
      END AS [slaStateCode]
    , sla.[slaStartDate]
    , sla.[slaStopDate]
    , sla.[slaCompletionDate]
    , sla.[lastCalculatedDate]
    , sla.[ticketSLAActive]
FROM [Tickets].[TicketSLA] sla
CROSS APPLY (
    SELECT ISNULL(sla.[elapsedMinutes], 0)
         + CASE
             WHEN sla.[slaStopDate] IS NULL AND sla.[lastCalculatedDate] < GETDATE()
               THEN DATEDIFF(SECOND, sla.[lastCalculatedDate], GETDATE()) / 60
             ELSE 0
           END AS [elapsedMinutes]
) live;

GO
