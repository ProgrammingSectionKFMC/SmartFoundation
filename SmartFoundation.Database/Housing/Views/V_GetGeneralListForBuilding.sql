CREATE VIEW [Housing].[V_GetGeneralListForBuilding]
AS
WITH EligibleBuildings AS
(
    SELECT
        bd.buildingDetailsID, bd.buildingDetailsNo, bd.buildingDetailsRooms,
        bd.buildingLevelsCount, bd.buildingDetailsArea, bd.buildingDetailsCoordinates,
        bd.buildingTypeID_FK, bt.buildingTypeName_A,
        bd.buildingUtilityTypeID_FK, bu.buildingUtilityTypeName_A,
        bd.militaryLocationID_FK, ml.militaryLocationName_A,
        mac.militaryAreaCityName_A, ma.militaryAreaName_A,
        bd.buildingClassID_FK, bc.buildingClassName_A,
        bd.buildingDetailsTel_1, bd.buildingDetailsTel_2, bd.buildingDetailsRemark,
        bd.buildingDetailsStartDate, bd.buildingDetailsEndDate,
        bd.buildingDetailsActive, bu.buildingUtilityIsRent,
        bd.IdaraId_FK AS BuildingIdaraID,
        i.idaraLongName_A AS BuildingIdaraName,
        bt.IdaraId_FK AS BuildingTypeIdaraID,
        bu.IdaraId_FK AS BuildingUtilityTypeIdaraID,
        ml.IdaraId_FK AS MilitaryLocationIdaraID,
        bc.IdaraId_FK AS BuildingClassIdaraID
    FROM Housing.BuildingDetails bd
    JOIN Housing.BuildingType bt ON bt.buildingTypeID = bd.buildingTypeID_FK AND bt.buildingTypeActive = 1
    JOIN Housing.BuildingUtilityType bu ON bu.buildingUtilityTypeID = bd.buildingUtilityTypeID_FK AND bu.buildingUtilityTypeActive = 1
    JOIN Housing.MilitaryLocation ml ON ml.militaryLocationID = bd.militaryLocationID_FK AND ml.militaryLocationActive = 1
    JOIN Housing.MilitaryAreaCity mac ON mac.militaryAreaCityID = ml.militaryAreaCityID_FK AND mac.militaryAreaCityActive = 1
    JOIN Housing.MilitaryArea ma ON ma.militaryAreaID = mac.militaryAreaID_FK AND ma.militaryAreaIsActive = 1
    JOIN Housing.BuildingClass bc ON bc.buildingClassID = bd.buildingClassID_FK AND bc.buildingClassActive = 1
    JOIN dbo.Idara i ON i.idaraID = bd.IdaraId_FK
    WHERE bd.buildingDetailsActive = 1
      AND bd.buildingDetailsStartDate IS NOT NULL
      AND bu.buildingUtilityTypeStartDate IS NOT NULL
      AND (bd.buildingDetailsEndDate IS NULL OR bd.buildingDetailsEndDate > GETDATE())
      AND (bu.buildingUtilityTypeEndDate IS NULL OR bu.buildingUtilityTypeEndDate > GETDATE())
),
/* Treat original and confirmed sibling offers as ONE logical offer.
   A direct outcome of ANY sibling closes or advances the logical offer. */
OpenOfferGroups AS
(
    SELECT
        a.buildingDetailsID_FK AS BuildingID,
        a.IdaraId_FK AS IdaraID,
        a.residentInfoID_FK AS ResidentID,
        a.buildingActionParentID AS ParentID,
        a.buildingActionTypeID_FK AS OfferType,
        MAX(a.buildingActionID) AS OfferID,
        MAX(a.entryDate) AS OfferDate
    FROM Housing.BuildingAction a
    WHERE a.buildingActionActive = 1
      AND a.buildingActionTypeID_FK IN (38, 40)
      AND a.buildingDetailsID_FK IS NOT NULL
      AND a.residentInfoID_FK IS NOT NULL
      AND a.buildingActionParentID IS NOT NULL
      AND NOT EXISTS
      (
          SELECT 1
          FROM Housing.BuildingAction sibling
          JOIN Housing.BuildingAction outcome
            ON outcome.buildingActionParentID = sibling.buildingActionID
           AND outcome.buildingActionActive = 1
           AND outcome.IdaraId_FK = sibling.IdaraId_FK
           AND outcome.residentInfoID_FK = sibling.residentInfoID_FK
           AND outcome.buildingDetailsID_FK = sibling.buildingDetailsID_FK
           AND
           (
               outcome.buildingActionTypeID_FK IN (39, 41, 42, 44, 45)
               OR
               (
                   outcome.buildingActionTypeID_FK = 43
                   AND EXISTS
                   (
                       SELECT 1 FROM Housing.BuildingAction replacement
                       WHERE replacement.buildingActionParentID = outcome.buildingActionID
                         AND replacement.buildingActionActive = 1
                         AND replacement.IdaraId_FK = sibling.IdaraId_FK
                         AND replacement.residentInfoID_FK = sibling.residentInfoID_FK
                         AND replacement.buildingDetailsID_FK IS NOT NULL
                         AND replacement.buildingDetailsID_FK <> sibling.buildingDetailsID_FK
                         AND replacement.buildingActionTypeID_FK IN (38, 40)
                   )
               )
           )
          WHERE sibling.buildingDetailsID_FK = a.buildingDetailsID_FK
            AND sibling.IdaraId_FK = a.IdaraId_FK
            AND sibling.residentInfoID_FK = a.residentInfoID_FK
            AND sibling.buildingActionParentID = a.buildingActionParentID
            AND sibling.buildingActionTypeID_FK = a.buildingActionTypeID_FK
            AND sibling.buildingActionActive = 1
      )
    GROUP BY a.buildingDetailsID_FK, a.IdaraId_FK, a.residentInfoID_FK,
             a.buildingActionParentID, a.buildingActionTypeID_FK
),
OpenOffers AS
(
    SELECT g.*,
           COUNT_BIG(*) OVER (PARTITION BY g.BuildingID, g.IdaraID) AS OpenOfferCount,
           ROW_NUMBER() OVER
           (PARTITION BY g.BuildingID, g.IdaraID
            ORDER BY g.OfferDate DESC, g.OfferID DESC) AS rn
    FROM OpenOfferGroups g
),
/* The live 45/46/47 leaf may originate from primary or side waiting lists.
   Children can be in a different building: swapping/canceling must close the leaf. */
PendingHousing AS
(
    SELECT a.buildingDetailsID_FK AS BuildingID,
           a.IdaraId_FK AS IdaraID,
           a.residentInfoID_FK AS ResidentID,
           a.buildingActionID AS StageID,
           a.buildingActionTypeID_FK AS StageType,
           a.entryDate AS StageDate,
           COUNT_BIG(*) OVER (PARTITION BY a.buildingDetailsID_FK, a.IdaraId_FK) AS PendingCount,
           ROW_NUMBER() OVER
           (PARTITION BY a.buildingDetailsID_FK, a.IdaraId_FK
            ORDER BY a.entryDate DESC, a.buildingActionID DESC) AS rn
    FROM Housing.BuildingAction a
    WHERE a.buildingActionActive = 1
      AND a.buildingActionTypeID_FK IN (45, 46, 47)
      AND a.buildingDetailsID_FK IS NOT NULL
      AND a.residentInfoID_FK IS NOT NULL
      AND NOT EXISTS
      (
          SELECT 1 FROM Housing.BuildingAction child
          WHERE child.buildingActionParentID = a.buildingActionID
            AND child.buildingActionActive = 1
            AND child.IdaraId_FK = a.IdaraId_FK
            AND child.residentInfoID_FK = a.residentInfoID_FK
      )
),
Evidence AS
(
    SELECT b.*,
           oo.OfferID, oo.OfferDate, oo.ResidentID AS OfferResidentID, oo.OpenOfferCount,
           ph.StageID, ph.StageDate, ph.ResidentID AS StageResidentID, ph.PendingCount,
           op.buildingActionID AS OpID, op.buildingActionTypeID_FK AS OpType,
           op.entryDate AS OpDate,
           h2.buildingActionID AS H2ID, h2.residentInfoID_FK AS H2ResidentID,
           h2.entryDate AS H2Date,
           re.buildingActionID AS ResidentEventID,
           re.buildingActionTypeID_FK AS ResidentEventType,
           re.entryDate AS ResidentEventDate,
           release.entryDate AS ReleaseDate,
           grace.buildingActionID AS OpenGraceID,
           grace.residentInfoID_FK AS OpenGraceResidentID,
           grace.entryDate AS OpenGraceDate
    FROM EligibleBuildings b
    LEFT JOIN OpenOffers oo
      ON oo.BuildingID = b.buildingDetailsID
     AND oo.IdaraID = b.BuildingIdaraID AND oo.rn = 1
    LEFT JOIN PendingHousing ph
      ON ph.BuildingID = b.buildingDetailsID
     AND ph.IdaraID = b.BuildingIdaraID AND ph.rn = 1
    OUTER APPLY
    (
        SELECT TOP (1) a.buildingActionID, a.buildingActionTypeID_FK, a.entryDate
        FROM Housing.BuildingAction a
        WHERE a.buildingDetailsID_FK = b.buildingDetailsID
          AND a.IdaraId_FK = b.BuildingIdaraID
          AND a.buildingActionActive = 1
          AND a.residentInfoID_FK IS NULL
          AND a.buildingActionTypeID_FK IN (4,5,9,10,11,12,13,14,15,16,17,29,30,31,62)
        ORDER BY a.entryDate DESC, a.buildingActionID DESC
    ) op
    OUTER APPLY
    (
        SELECT TOP (1) a.buildingActionID, a.residentInfoID_FK, a.entryDate
        FROM Housing.BuildingAction a
        WHERE a.buildingDetailsID_FK = b.buildingDetailsID
          AND a.IdaraId_FK = b.BuildingIdaraID
          AND a.buildingActionActive = 1
          AND a.residentInfoID_FK IS NOT NULL
          AND a.buildingActionTypeID_FK = 2
        ORDER BY a.entryDate DESC, a.buildingActionID DESC
    ) h2
    OUTER APPLY
    (
        SELECT TOP (1) a.buildingActionID, a.buildingActionTypeID_FK, a.entryDate
        FROM Housing.BuildingAction a
        WHERE a.buildingDetailsID_FK = b.buildingDetailsID
          AND a.IdaraId_FK = b.BuildingIdaraID
          AND a.residentInfoID_FK = h2.residentInfoID_FK
          AND a.buildingActionActive = 1
          AND a.buildingActionTypeID_FK IN (2,3,24,48,49,50,51,52,54,55,56,57,58,59,60,61)
          AND (a.entryDate > h2.entryDate OR
               (a.entryDate = h2.entryDate AND a.buildingActionID >= h2.buildingActionID))
        ORDER BY a.entryDate DESC, a.buildingActionID DESC
    ) re
    OUTER APPLY
    (
        /* 57 is the operational release boundary; later 58/3 are financial. */
        SELECT TOP (1) a.entryDate
        FROM Housing.BuildingAction a
        WHERE a.buildingDetailsID_FK = b.buildingDetailsID
          AND a.IdaraId_FK = b.BuildingIdaraID
          AND a.residentInfoID_FK = h2.residentInfoID_FK
          AND a.buildingActionActive = 1
          AND a.buildingActionTypeID_FK IN (57, 3)
          AND a.entryDate >= h2.entryDate
        ORDER BY CASE WHEN a.buildingActionTypeID_FK = 57 THEN 0 ELSE 1 END,
                 a.entryDate DESC, a.buildingActionID DESC
    ) release
    OUTER APPLY
    (
        /* A different resident may have a later CURRENT 24, even if their 2
           started earlier than the most recent 2 selected above (house 1847).
           This finds evidence, not an unconditional override of occupancy. */
        SELECT TOP (1)
            a.buildingActionID,
            a.residentInfoID_FK,
            a.entryDate
        FROM Housing.BuildingAction a
        WHERE a.buildingDetailsID_FK = b.buildingDetailsID
          AND a.IdaraId_FK = b.BuildingIdaraID
          AND a.buildingActionActive = 1
          AND a.buildingActionTypeID_FK = 24
          AND a.residentInfoID_FK IS NOT NULL
          AND EXISTS
          (
              SELECT 1 FROM Housing.BuildingAction h
              WHERE h.buildingDetailsID_FK = a.buildingDetailsID_FK
                AND h.IdaraId_FK = a.IdaraId_FK
                AND h.residentInfoID_FK = a.residentInfoID_FK
                AND h.buildingActionTypeID_FK = 2
                AND h.buildingActionActive = 1
                AND h.entryDate <= a.entryDate
          )
          AND NOT EXISTS
          (
              /* Any later resident-stage event must be interpreted before
                 allowing this grace to represent current residence. */
              SELECT 1 FROM Housing.BuildingAction later
              WHERE later.buildingDetailsID_FK = a.buildingDetailsID_FK
                AND later.IdaraId_FK = a.IdaraId_FK
                AND later.residentInfoID_FK = a.residentInfoID_FK
                AND later.buildingActionActive = 1
                AND later.buildingActionTypeID_FK IN
                    (2,3,24,48,49,50,51,52,54,55,56,57,58,59,60,61)
                AND
                (
                    later.entryDate > a.entryDate
                    OR
                    (later.entryDate = a.entryDate
                     AND later.buildingActionID > a.buildingActionID)
                )
          )
        ORDER BY a.entryDate DESC, a.buildingActionID DESC
    ) grace
),
Resolved AS
(
    SELECT e.*,
    CASE
        /* Multiple independent open offers/stages are conflicts, NOT ready. */
        WHEN e.OpenOfferCount > 1 OR e.PendingCount > 1 THEN CAST(NULL AS BIGINT)
        WHEN e.OfferID IS NOT NULL AND e.StageID IS NOT NULL
             AND e.OfferResidentID <> e.StageResidentID THEN CAST(NULL AS BIGINT)
        /* Ongoing resident cycle must not be overwritten by an unrelated claim. */
        WHEN e.ResidentEventType IN (2,24,48,49,50,51,52,54,55,56,59,60,61)
             AND ( (e.OfferID IS NOT NULL AND e.OfferResidentID <> e.H2ResidentID)
                   OR (e.StageID IS NOT NULL AND e.StageResidentID <> e.H2ResidentID)
                   OR (e.OpID IS NOT NULL AND e.OpDate > e.H2Date) )
             THEN CAST(NULL AS BIGINT)
        WHEN e.ResidentEventType IN (2,24,48,49,50,51,52,54,55,56,59,60,61)
             THEN e.ResidentEventID
        /* If the newest 2-cycle is already released, another resident may
           have a more recent, still-unclosed grace 24 (e.g. house 1847).
           Do NOT apply when a new open offer/stage belongs to someone else. */
        WHEN e.ResidentEventType IN (3,57,58)
             AND e.OpenGraceID IS NOT NULL
             AND e.OpenGraceDate > e.ResidentEventDate
             AND (e.OpID IS NULL OR e.OpenGraceDate > e.OpDate)
             AND
             (
                 (e.OfferID IS NOT NULL
                  AND e.OfferResidentID <> e.OpenGraceResidentID)
                 OR
                 (e.StageID IS NOT NULL
                  AND e.StageResidentID <> e.OpenGraceResidentID)
             )
             THEN CAST(NULL AS BIGINT)
        WHEN e.ResidentEventType IN (3,57,58)
             AND e.OpenGraceID IS NOT NULL
             AND e.OpenGraceDate > e.ResidentEventDate
             AND (e.OpID IS NULL OR e.OpenGraceDate > e.OpDate)
             THEN e.OpenGraceID
        /* A genuine pending 45/46/47 blocks readiness without a period record. */
        WHEN e.StageID IS NOT NULL THEN e.StageID
        /* A newer NON-READY independent house operation is shown as its real
           action rather than NULL. It does NOT terminate the old offer;
           any business conflict still requires validation before a write.
           Never use this branch to return type 5. */
        WHEN e.OfferID IS NOT NULL AND e.OpID IS NOT NULL
             AND e.OpDate > e.OfferDate AND e.OpType <> 5
             THEN e.OpID
        WHEN e.OfferID IS NOT NULL THEN e.OfferID
        /* Financial 58/3 after 57 must not roll back a newer operational cycle. */
        WHEN e.ResidentEventType IN (3,57,58) AND e.OpID IS NOT NULL
             AND e.OpDate > COALESCE(e.ReleaseDate, e.ResidentEventDate)
             THEN e.OpID
        WHEN e.ResidentEventType IN (3,57,58) THEN e.ResidentEventID
        WHEN e.ResidentEventID IS NULL THEN e.OpID
        ELSE CAST(NULL AS BIGINT)
    END AS EffectiveActionID
    FROM Evidence e
)
SELECT
    b.buildingDetailsID, b.buildingDetailsNo, b.buildingDetailsRooms,
    b.buildingLevelsCount, b.buildingDetailsArea, b.buildingDetailsCoordinates,
    b.buildingTypeID_FK, b.buildingTypeName_A,
    b.buildingUtilityTypeID_FK, b.buildingUtilityTypeName_A,
    b.militaryLocationID_FK, b.militaryLocationName_A,
    b.militaryAreaCityName_A, b.militaryAreaName_A,
    b.buildingClassID_FK, b.buildingClassName_A,
    b.buildingDetailsTel_1, b.buildingDetailsTel_2, b.buildingDetailsRemark,
    b.buildingDetailsStartDate, b.buildingDetailsEndDate, b.buildingDetailsActive,
    b.buildingUtilityIsRent, b.BuildingIdaraID, b.BuildingIdaraName,
    b.BuildingTypeIdaraID, b.BuildingUtilityTypeIdaraID,
    b.MilitaryLocationIdaraID, b.BuildingClassIdaraID,
    ea.buildingActionID AS LastActionID,
    ea.buildingActionTypeID_FK AS LastActionTypeID,
    bat.buildingActionTypeName_A AS LastActionTypeName,
    bat.buildingActionTypeBuildingAlias AS LastActionTypeBuildingAlias,
    ea.entryDate AS LastActionEntryDate,
    ea.buildingActionNote AS LastActionNote
FROM Resolved b
LEFT JOIN Housing.BuildingAction ea
  ON ea.buildingActionID = b.EffectiveActionID
 AND ea.buildingDetailsID_FK = b.buildingDetailsID
 AND ea.IdaraId_FK = b.BuildingIdaraID
 AND ea.buildingActionActive = 1
LEFT JOIN Housing.BuildingActionType bat
  ON bat.buildingActionTypeID = ea.buildingActionTypeID_FK;

GO

EXECUTE sp_addextendedproperty @name = N'MS_DiagramPane1', @value = N'[0E232FF0-B466-11cf-A24F-00AA00A3EFFF, 1.00]
Begin DesignProperties = 
   Begin PaneConfigurations = 
      Begin PaneConfiguration = 0
         NumPanes = 4
         Configuration = "(H (1[40] 4[20] 2[20] 3) )"
      End
      Begin PaneConfiguration = 1
         NumPanes = 3
         Configuration = "(H (1 [50] 4 [25] 3))"
      End
      Begin PaneConfiguration = 2
         NumPanes = 3
         Configuration = "(H (1 [50] 2 [25] 3))"
      End
      Begin PaneConfiguration = 3
         NumPanes = 3
         Configuration = "(H (4 [30] 2 [40] 3))"
      End
      Begin PaneConfiguration = 4
         NumPanes = 2
         Configuration = "(H (1 [56] 3))"
      End
      Begin PaneConfiguration = 5
         NumPanes = 2
         Configuration = "(H (2 [66] 3))"
      End
      Begin PaneConfiguration = 6
         NumPanes = 2
         Configuration = "(H (4 [50] 3))"
      End
      Begin PaneConfiguration = 7
         NumPanes = 1
         Configuration = "(V (3))"
      End
      Begin PaneConfiguration = 8
         NumPanes = 3
         Configuration = "(H (1[56] 4[18] 2) )"
      End
      Begin PaneConfiguration = 9
         NumPanes = 2
         Configuration = "(H (1 [75] 4))"
      End
      Begin PaneConfiguration = 10
         NumPanes = 2
         Configuration = "(H (1[66] 2) )"
      End
      Begin PaneConfiguration = 11
         NumPanes = 2
         Configuration = "(H (4 [60] 2))"
      End
      Begin PaneConfiguration = 12
         NumPanes = 1
         Configuration = "(H (1) )"
      End
      Begin PaneConfiguration = 13
         NumPanes = 1
         Configuration = "(V (4))"
      End
      Begin PaneConfiguration = 14
         NumPanes = 1
         Configuration = "(V (2))"
      End
      ActivePaneConfig = 0
   End
   Begin DiagramPane = 
      Begin Origin = 
         Top = 0
         Left = 0
      End
      Begin Tables = 
      End
   End
   Begin SQLPane = 
   End
   Begin DataPane = 
      Begin ParameterDefaults = ""
      End
      Begin ColumnWidths = 32
         Width = 284
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
      End
   End
   Begin CriteriaPane = 
      Begin ColumnWidths = 11
         Column = 1440
         Alias = 900
         Table = 1170
         Output = 720
         Append = 1400
         NewValue = 1170
         SortType = 1350
         SortOrder = 1410
         GroupBy = 1350
         Filter = 1350
         Or = 1350
         Or = 1350
         Or = 1350
      End
   End
End
', @level0type = N'SCHEMA', @level0name = N'Housing', @level1type = N'VIEW', @level1name = N'V_GetGeneralListForBuilding';


GO

EXECUTE sp_addextendedproperty @name = N'MS_DiagramPane11', @value = N'[0E232FF0-B466-11cf-A24F-00AA00A3EFFF, 1.00]
Begin DesignProperties = 
   Begin PaneConfigurations = 
      Begin PaneConfiguration = 0
         NumPanes = 4
         Configuration = "(H (1[40] 4[20] 2[20] 3) )"
      End
      Begin PaneConfiguration = 1
         NumPanes = 3
         Configuration = "(H (1 [50] 4 [25] 3))"
      End
      Begin PaneConfiguration = 2
         NumPanes = 3
         Configuration = "(H (1 [50] 2 [25] 3))"
      End
      Begin PaneConfiguration = 3
         NumPanes = 3
         Configuration = "(H (4 [30] 2 [40] 3))"
      End
      Begin PaneConfiguration = 4
         NumPanes = 2
         Configuration = "(H (1 [56] 3))"
      End
      Begin PaneConfiguration = 5
         NumPanes = 2
         Configuration = "(H (2 [66] 3))"
      End
      Begin PaneConfiguration = 6
         NumPanes = 2
         Configuration = "(H (4 [50] 3))"
      End
      Begin PaneConfiguration = 7
         NumPanes = 1
         Configuration = "(V (3))"
      End
      Begin PaneConfiguration = 8
         NumPanes = 3
         Configuration = "(H (1[56] 4[18] 2) )"
      End
      Begin PaneConfiguration = 9
         NumPanes = 2
         Configuration = "(H (1 [75] 4))"
      End
      Begin PaneConfiguration = 10
         NumPanes = 2
         Configuration = "(H (1[66] 2) )"
      End
      Begin PaneConfiguration = 11
         NumPanes = 2
         Configuration = "(H (4 [60] 2))"
      End
      Begin PaneConfiguration = 12
         NumPanes = 1
         Configuration = "(H (1) )"
      End
      Begin PaneConfiguration = 13
         NumPanes = 1
         Configuration = "(V (4))"
      End
      Begin PaneConfiguration = 14
         NumPanes = 1
         Configuration = "(V (2))"
      End
      ActivePaneConfig = 0
   End
   Begin DiagramPane = 
      Begin Origin = 
         Top = 0
         Left = 0
      End
      Begin Tables = 
      End
   End
   Begin SQLPane = 
   End
   Begin DataPane = 
      Begin ParameterDefaults = ""
      End
      Begin ColumnWidths = 32
         Width = 284
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
         Width = 1500
      End
   End
   Begin CriteriaPane = 
      Begin ColumnWidths = 11
         Column = 1440
         Alias = 900
         Table = 1170
         Output = 720
         Append = 1400
         NewValue = 1170
         SortType = 1350
         SortOrder = 1410
         GroupBy = 1350
         Filter = 1350
         Or = 1350
         Or = 1350
         Or = 1350
      End
   End
End
', @level0type = N'SCHEMA', @level0name = N'Housing', @level1type = N'VIEW', @level1name = N'V_GetGeneralListForBuilding';


GO

EXECUTE sp_addextendedproperty @name = N'MS_DiagramPaneCount', @value = 1, @level0type = N'SCHEMA', @level0name = N'Housing', @level1type = N'VIEW', @level1name = N'V_GetGeneralListForBuilding';


GO

EXECUTE sp_addextendedproperty @name = N'MS_DiagramPaneCount1', @value = 1, @level0type = N'SCHEMA', @level0name = N'Housing', @level1type = N'VIEW', @level1name = N'V_GetGeneralListForBuilding';


GO

