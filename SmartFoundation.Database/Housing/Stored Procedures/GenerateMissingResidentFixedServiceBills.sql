
/*
  Candidate source replacement for Housing.GenerateMissingResidentFixedServiceBills.
  Do NOT execute against production before compiling in a test database and running
  the supplied acceptance tests. This is a proposal based on GitHub source only.

  Billing priority for EACH SERVICE and EACH DAY:
     - no service in department/building: no bill;
     - reading meter: no estimated/fixed bill;
     - -- reading/fixed meter: LINKED_METER (no new bill);
     - no meter + effective policy + eligible room: SPACE_ESTIMATED;
     - no meter + no applicable room-policy: SERVICE_FIXED fallback.
  Sub-periods split by month, policy, room configuration, tax and gaps.
*/
CREATE   PROCEDURE [Housing].[GenerateMissingResidentFixedServiceBills]
(
      @ResidentInfoID BIGINT
    , @GeneralNo BIGINT
    , @BuildingDetailsID BIGINT
    , @OccupentDate DATE
    , @IdaraID BIGINT
    , @EntryData NVARCHAR(20)
    , @HostName NVARCHAR(200)
)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @LastBillDate DATE = EOMONTH(DATEADD(MONTH, -1, GETDATE()));
    IF @ResidentInfoID IS NULL OR @BuildingDetailsID IS NULL OR @IdaraID IS NULL
       OR @OccupentDate IS NULL OR @OccupentDate > @LastBillDate
        RETURN;

    IF DATEDIFF(DAY, @OccupentDate, @LastBillDate) > 32760
        THROW 50001, N'فترة الفوترة التاريخية أطول من الحد المدعوم؛ يجب تجزئتها.', 1;

    CREATE TABLE #BillingDays
    (
        BillDay DATE NOT NULL,
        ServiceID INT NOT NULL,
        Method NVARCHAR(30) NOT NULL,
        PolicyID BIGINT NULL,
        RoomHash VARBINARY(32) NULL,
        TaxID INT NULL,
        PRIMARY KEY CLUSTERED (ServiceID, BillDay)
    );

    ;WITH Days AS
    (
        SELECT @OccupentDate AS BillDay
        UNION ALL
        SELECT DATEADD(DAY, 1, BillDay)
        FROM Days WHERE BillDay < @LastBillDate
    ),
    Services AS
    (
        SELECT d.BillDay, st.meterServiceTypeID AS ServiceID
        FROM Days d
        JOIN Housing.BuildingDetails building
          ON building.buildingDetailsID = @BuildingDetailsID
         AND building.IdaraId_FK = @IdaraID
         AND (building.buildingDetailsStartDate IS NULL OR CONVERT(DATE,building.buildingDetailsStartDate) <= d.BillDay)
         AND (building.buildingDetailsEndDate IS NULL OR CONVERT(DATE,building.buildingDetailsEndDate) >= d.BillDay)
        JOIN Housing.MeterServiceType st
          ON st.meterServiceTypeActive = 1
         AND (st.meterServiceTypeStartDate IS NULL OR CONVERT(DATE,st.meterServiceTypeStartDate) <= d.BillDay)
         AND (st.meterServiceTypeEndDate IS NULL OR CONVERT(DATE,st.meterServiceTypeEndDate) >= d.BillDay)
        WHERE EXISTS
        (
            SELECT 1 FROM Housing.MeterServiceTypeLinkedWithIdara l
            WHERE l.MeterServiceTypeID_FK=st.meterServiceTypeID
              AND l.Idara_FK=@IdaraID
              AND (l.MeterServiceTypeLinkedWithIdaraActive=1 OR l.MeterServiceTypeLinkedWithIdaraEndDate IS NOT NULL)
              AND (l.MeterServiceTypeLinkedWithIdaraStartDate IS NULL OR CONVERT(DATE,l.MeterServiceTypeLinkedWithIdaraStartDate)<=d.BillDay)
              AND (l.MeterServiceTypeLinkedWithIdaraEndDate IS NULL OR CONVERT(DATE,l.MeterServiceTypeLinkedWithIdaraEndDate)>=d.BillDay)
        )
        AND EXISTS
        (
            SELECT 1 FROM Housing.BuildingDetailsMeterServices bms
            WHERE bms.BuildingDetailsID_FK=@BuildingDetailsID
              AND bms.IdaraId_FK=@IdaraID AND bms.MeterServicesTypeID_FK=st.meterServiceTypeID
              AND (bms.BuildingDetailsMeterServicesActive=1 OR bms.BuildingDetailsMeterServicesEndDate IS NOT NULL)
              AND (bms.BuildingDetailsMeterServicesStartDate IS NULL OR CONVERT(DATE,bms.BuildingDetailsMeterServicesStartDate)<=d.BillDay)
              AND (bms.BuildingDetailsMeterServicesEndDate IS NULL OR CONVERT(DATE,bms.BuildingDetailsMeterServicesEndDate)>=d.BillDay)
        )
        AND EXISTS
        (
            SELECT 1 FROM Housing.BillChargeType bc
            WHERE bc.MeterServiceTypeID_FK=st.meterServiceTypeID AND bc.BillChargeTypeActive=1
        )
    )
    INSERT INTO #BillingDays(BillDay,ServiceID,Method,PolicyID,RoomHash,TaxID)
    SELECT sd.BillDay, sd.ServiceID,
           CASE
    -- وجود عداد مرتبط بالخدمة:
    -- لا ننشئ فاتورة ثابتة أو تقديرية من هذا المسار.
    WHEN readingMeter.HasMeter = 1
      OR fixedMeter.HasMeter = 1
        THEN N'LINKED_METER'

    -- لا يوجد عداد، وتوجد سياسة فراغات سارية
    -- وفراغات مؤهلة للخدمة.
    WHEN policy.EstimatedBillingPolicyID IS NOT NULL
         AND NULLIF(rooms.Signature, N'') IS NOT NULL
        THEN N'SPACE_ESTIMATED'

    -- لا يوجد عداد ولا سياسة فراغات مؤهلة:
    -- نعود إلى التعرفة الثابتة التاريخية.
    ELSE N'SERVICE_FIXED'
END AS Method,
           policy.EstimatedBillingPolicyID,
           CASE WHEN NULLIF(rooms.Signature,N'') IS NULL THEN NULL
                ELSE HASHBYTES('SHA2_256',rooms.Signature) END,
           tax.taxID
    FROM Services sd
    OUTER APPLY
    (
        SELECT TOP(1) 1 AS HasMeter
        FROM Housing.MeterForBuilding link
        JOIN Housing.Meter meter ON meter.meterID=link.meterID_FK
        JOIN Housing.MeterType meterType ON meterType.meterTypeID=meter.meterTypeID_FK
        WHERE link.buildingDetailsID_FK=@BuildingDetailsID AND link.IdaraID_FK=@IdaraID
          AND meterType.meterServiceTypeID_FK=sd.ServiceID
          AND (
    link.meterForBuildingActive = 1
    OR link.meterForBuildingEndDate IS NOT NULL
)
AND (
    meter.meterActive = 1
    OR meter.meterEndDate IS NOT NULL
)
AND (
    meterType.meterTypeActive = 1
    OR meterType.meterTypeEndDate IS NOT NULL
)
          AND meterType.MeterCalculateTypeID_FK=1
          AND (link.meterForBuildingStartDate IS NULL OR CONVERT(DATE,link.meterForBuildingStartDate)<=sd.BillDay)
          AND (link.meterForBuildingEndDate IS NULL OR CONVERT(DATE,link.meterForBuildingEndDate)>=sd.BillDay)
          AND (meter.meterStartDate IS NULL OR CONVERT(DATE,meter.meterStartDate)<=sd.BillDay)
          AND (meter.meterEndDate IS NULL OR CONVERT(DATE,meter.meterEndDate)>=sd.BillDay)
          AND (meterType.meterTypeStartDate IS NULL OR CONVERT(DATE,meterType.meterTypeStartDate)<=sd.BillDay)
          AND (meterType.meterTypeEndDate IS NULL OR CONVERT(DATE,meterType.meterTypeEndDate)>=sd.BillDay)
    ) readingMeter
    OUTER APPLY
    (
        SELECT TOP(1) 1 AS HasMeter
        FROM Housing.MeterForBuilding link
        JOIN Housing.Meter meter ON meter.meterID=link.meterID_FK
        JOIN Housing.MeterType meterType ON meterType.meterTypeID=meter.meterTypeID_FK
        WHERE link.buildingDetailsID_FK=@BuildingDetailsID AND link.IdaraID_FK=@IdaraID
          AND meterType.meterServiceTypeID_FK=sd.ServiceID
          AND (
    link.meterForBuildingActive = 1
    OR link.meterForBuildingEndDate IS NOT NULL
)
AND (
    meter.meterActive = 1
    OR meter.meterEndDate IS NOT NULL
)
AND (
    meterType.meterTypeActive = 1
    OR meterType.meterTypeEndDate IS NOT NULL
)
          AND meterType.MeterCalculateTypeID_FK=2
          AND meterType.IdaraId_FK=@IdaraID
          AND (link.meterForBuildingStartDate IS NULL OR CONVERT(DATE,link.meterForBuildingStartDate)<=sd.BillDay)
          AND (link.meterForBuildingEndDate IS NULL OR CONVERT(DATE,link.meterForBuildingEndDate)>=sd.BillDay)
          AND (meter.meterStartDate IS NULL OR CONVERT(DATE,meter.meterStartDate)<=sd.BillDay)
          AND (meter.meterEndDate IS NULL OR CONVERT(DATE,meter.meterEndDate)>=sd.BillDay)
          AND (meterType.meterTypeStartDate IS NULL OR CONVERT(DATE,meterType.meterTypeStartDate)<=sd.BillDay)
          AND (meterType.meterTypeEndDate IS NULL OR CONVERT(DATE,meterType.meterTypeEndDate)>=sd.BillDay)
    ) fixedMeter
    OUTER APPLY
    (
        SELECT TOP(1) p.EstimatedBillingPolicyID
        FROM Housing.EstimatedBillingPolicy p
        WHERE p.EstimatedBillingPolicyActive=1
          AND (p.IdaraID_FK=@IdaraID OR p.IdaraID_FK IS NULL)
          AND p.EffectiveFrom<=sd.BillDay
          AND (p.EffectiveTo IS NULL OR p.EffectiveTo>=sd.BillDay)
        ORDER BY CASE WHEN p.IdaraID_FK=@IdaraID THEN 0 ELSE 1 END,
                 p.EffectiveFrom DESC,p.EstimatedBillingPolicyID DESC
    ) policy
    OUTER APPLY
    (
        SELECT ISNULL((
            SELECT CONCAT(N'|',CONVERT(NVARCHAR(20),space.BuildingSpaceTypeID_FK),N':',CONVERT(NVARCHAR(30),COUNT_BIG(*)))
            FROM Housing.BuildingSpace space
            JOIN Housing.BuildingSpaceType stype ON stype.BuildingSpaceTypeID=space.BuildingSpaceTypeID_FK
            JOIN Housing.EstimatedBillingPolicyDetails rule_
              ON rule_.EstimatedBillingPolicyID_FK=policy.EstimatedBillingPolicyID
             AND rule_.MeterServiceTypeID_FK=sd.ServiceID
             AND rule_.BuildingSpaceTypeID_FK=space.BuildingSpaceTypeID_FK
             AND rule_.EstimatedBillingPolicyDetailsActive=1
            WHERE space.BuildingDetailsID_FK=@BuildingDetailsID
              AND space.BuildingSpaceActive=1 AND stype.BuildingSpaceTypeActive=1
              AND (space.BuildingSpaceStartDate IS NULL OR space.BuildingSpaceStartDate<=sd.BillDay)
              AND (space.BuildingSpaceEndDate IS NULL OR space.BuildingSpaceEndDate>=sd.BillDay)
              AND (stype.BuildingSpaceTypeStartDate IS NULL OR stype.BuildingSpaceTypeStartDate<=sd.BillDay)
              AND (stype.BuildingSpaceTypeEndDate IS NULL OR stype.BuildingSpaceTypeEndDate>=sd.BillDay)
            GROUP BY space.BuildingSpaceTypeID_FK
            ORDER BY space.BuildingSpaceTypeID_FK
            FOR XML PATH(''),TYPE
        ).value('.','nvarchar(max)'),N'') AS Signature
    ) rooms
    OUTER APPLY
    (
        SELECT TOP(1) t.taxID
        FROM dbo.Tax t
        WHERE t.taxActive=1 AND CONVERT(DATE,t.taxStartDate)<=sd.BillDay
          AND (t.taxEndDate IS NULL OR CONVERT(DATE,t.taxEndDate)>=sd.BillDay)
        ORDER BY t.taxStartDate DESC,t.taxID DESC
    ) tax
    WHERE NOT EXISTS
    (
        SELECT 1 FROM Housing.Bills b
        LEFT JOIN Housing.BillChargeType bc ON bc.BillChargeTypeID=b.BillChargeTypeID_FK
        WHERE b.residentInfoID_FK=@ResidentInfoID
          AND b.buildingDetailsID=@BuildingDetailsID AND b.idaraID_FK=@IdaraID
          AND b.BillActive=1
          AND COALESCE(b.meterServiceTypeID,bc.MeterServiceTypeID_FK)=sd.ServiceID
          AND COALESCE(CONVERT(DATE,b.BillsFromDate),
                       CASE WHEN b.PeriodYear BETWEEN 1753 AND 9999 AND b.PeriodMonth BETWEEN 1 AND 12
                         THEN DATEFROMPARTS(b.PeriodYear,b.PeriodMonth,1) END)<=sd.BillDay
          AND COALESCE(CONVERT(DATE,b.BillsToDate),
                       CASE WHEN b.PeriodYear BETWEEN 1753 AND 9999 AND b.PeriodMonth BETWEEN 1 AND 12
                         THEN EOMONTH(DATEFROMPARTS(b.PeriodYear,b.PeriodMonth,1)) END)>=sd.BillDay
    )
    OPTION (MAXRECURSION 32767);

    CREATE TABLE #BillSegments
    (
        SegmentID INT IDENTITY(1,1) PRIMARY KEY,
        ServiceID INT NOT NULL,
        Method NVARCHAR(30) NOT NULL,
        BillFrom DATE NOT NULL,
        BillTo DATE NOT NULL
    );

    ;WITH Numbered AS
    (
      SELECT BillDay,ServiceID,Method,PolicyID,RoomHash,TaxID,
             YEAR(BillDay) AS Y, MONTH(BillDay) AS M,
             DATEADD(DAY,-CONVERT(INT,ROW_NUMBER() OVER
             (
                PARTITION BY ServiceID,Method,PolicyID,RoomHash,TaxID,YEAR(BillDay),MONTH(BillDay)
                ORDER BY BillDay
             )),BillDay) AS Island
      FROM #BillingDays
      WHERE Method <> N'LINKED_METER'
    )
    INSERT INTO #BillSegments(ServiceID,Method,BillFrom,BillTo)
    SELECT ServiceID,Method,MIN(BillDay),MAX(BillDay)
    FROM Numbered
    GROUP BY ServiceID,Method,PolicyID,RoomHash,TaxID,Y,M,Island;

    DECLARE @ServiceID INT, @Method NVARCHAR(30), @FromDate DATE, @ToDate DATE;
    DECLARE billing_cursor CURSOR LOCAL FAST_FORWARD FOR
      SELECT ServiceID,Method,BillFrom,BillTo
      FROM #BillSegments ORDER BY BillFrom,BillTo,ServiceID;

    OPEN billing_cursor;
    FETCH NEXT FROM billing_cursor INTO @ServiceID,@Method,@FromDate,@ToDate;
    WHILE @@FETCH_STATUS=0
    BEGIN
      IF @Method=N'SPACE_ESTIMATED'
      BEGIN
        EXEC Housing.GenerateEstimatedServiceBillForResidentPeriod
            @ResidentInfoID=@ResidentInfoID,
            @GeneralNo=@GeneralNo,
            @BuildingDetailsID=@BuildingDetailsID,
            @FromDate=@FromDate,
            @ToDate=@ToDate,
            @IdaraID=@IdaraID,
            @EntryData=@EntryData,
            @HostName=@HostName,
            @MeterServiceTypeID=@ServiceID;
      END
      ELSE IF @Method = N'SERVICE_FIXED'
      BEGIN
        EXEC Housing.GenerateFixedServiceBillsForResidentPeriod
            @ResidentInfoID=@ResidentInfoID,
            @GeneralNo=@GeneralNo,
            @BuildingDetailsID=@BuildingDetailsID,
            @FromDate=@FromDate,
            @ToDate=@ToDate,
            @IdaraID=@IdaraID,
            @EntryData=@EntryData,
            @HostName=@HostName,
            @MeterServiceTypeID=@ServiceID,
            @CalculationMethod=@Method;
      END;
      FETCH NEXT FROM billing_cursor INTO @ServiceID,@Method,@FromDate,@ToDate;
    END;
    CLOSE billing_cursor;
    DEALLOCATE billing_cursor;
END;

GO

