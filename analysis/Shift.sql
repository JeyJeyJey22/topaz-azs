SET BAIL ON;
SET LIST ON;
SET COUNT OFF;
SET TRANSACTION READ ONLY NO WAIT ISOLATION LEVEL SNAPSHOT;

WITH picked AS (
  SELECT FIRST 1 s."SessionID", s."SessionNum", s."StartDateTime", s."EndDateTime", s."Deleted", s."RegFault"
  FROM "sysSessions" s
  WHERE s."EndDateTime" > s."StartDateTime"
    AND s."EndDateTime" <= CURRENT_TIMESTAMP AND s."Deleted" = 0
  ORDER BY s."EndDateTime" DESC, s."SessionID" DESC
)
SELECT p."SessionID" AS PICKED_SESSION_ID, p."SessionNum" AS SHIFT_NUMBER,
       p."StartDateTime" AS SHIFT_START, p."EndDateTime" AS SHIFT_END,
       p."RegFault" AS FAULT_FLAG
FROM picked p;

WITH picked AS (
  SELECT FIRST 1 s."SessionID", s."SessionNum", s."StartDateTime", s."EndDateTime", s."Deleted", s."RegFault"
  FROM "sysSessions" s
  WHERE s."EndDateTime" > s."StartDateTime"
    AND s."EndDateTime" <= CURRENT_TIMESTAMP AND s."Deleted" = 0
  ORDER BY s."EndDateTime" DESC, s."SessionID" DESC
)
SELECT o."StatusOrder" AS FUEL_STATUS, o."PaymentModeID" AS PAY_MODE,
       o."FuelID" AS FUEL_ID, o."TankID" AS TANK_ID, COUNT(*) AS ORDER_COUNT,
       SUM(o."VolumeOrdered") AS VOL_ORDERED, SUM(o."Volume") AS VOL_RECORDED,
       SUM(o."Amount") AS FUEL_AMOUNT, SUM(o."AmountCash") AS CASH_AMOUNT,
       SUM(o."AmountCashless") AS NONCASH_AMOUNT, SUM(o."AmountDiscount") AS DISCOUNT_AMOUNT,
       SUM(o."AmountBonuses") AS BONUS_AMOUNT
FROM picked p JOIN "flOrders" o ON o."SessionID" = p."SessionID"
GROUP BY o."StatusOrder", o."PaymentModeID", o."FuelID", o."TankID";

WITH picked AS (
  SELECT FIRST 1 s."SessionID", s."SessionNum", s."StartDateTime", s."EndDateTime", s."Deleted", s."RegFault"
  FROM "sysSessions" s
  WHERE s."EndDateTime" > s."StartDateTime"
    AND s."EndDateTime" <= CURRENT_TIMESTAMP AND s."Deleted" = 0
  ORDER BY s."EndDateTime" DESC, s."SessionID" DESC
)
SELECT t."TankID" AS SHIFT_TANK_ID, t."TankNum" AS TANK_NUM, t."FuelName" AS FUEL_NAME,
       t."StartFuelVolume" AS START_VOLUME, t."ReceptVolume" AS RECEIPT_VOLUME,
       t."PumpVolume" AS PUMP_VOLUME, t."FactFuelVolume" AS FACT_VOLUME,
       t."InDuctVolume" AS IN_DUCT, t."OutDuctVolume" AS OUT_DUCT,
       t."LossVolume" AS LOSS_VOLUME, t."SurplusVolume" AS SURPLUS_VOLUME
FROM picked p JOIN "flSesTanks" t ON t."SessionID" = p."SessionID"
ORDER BY t."TankNum";

WITH picked AS (
  SELECT FIRST 1 s."SessionID", s."SessionNum", s."StartDateTime", s."EndDateTime", s."Deleted", s."RegFault"
  FROM "sysSessions" s
  WHERE s."EndDateTime" > s."StartDateTime"
    AND s."EndDateTime" <= CURRENT_TIMESTAMP AND s."Deleted" = 0
  ORDER BY s."EndDateTime" DESC, s."SessionID" DESC
)
SELECT r."TankID" AS RECEIPT_TANK, r."FuelID" AS FUEL_ID, COUNT(*) AS RECEIPT_COUNT,
       SUM(r."DocVolume") AS DOC_VOLUME, SUM(r."Discrepancy") AS RECEIPT_DIFF
FROM picked p JOIN "flRecepts" r ON r."SessionID" = p."SessionID"
GROUP BY r."TankID", r."FuelID";

WITH picked AS (
  SELECT FIRST 1 s."SessionID", s."SessionNum", s."StartDateTime", s."EndDateTime", s."Deleted", s."RegFault"
  FROM "sysSessions" s
  WHERE s."EndDateTime" > s."StartDateTime"
    AND s."EndDateTime" <= CURRENT_TIMESTAMP AND s."Deleted" = 0
  ORDER BY s."EndDateTime" DESC, s."SessionID" DESC
)
SELECT a."TankID" AS TECH_TANK, a."FuelID" AS FUEL_ID, COUNT(*) AS TECH_COUNT,
       SUM(a."Volume") AS TECH_RETURN_VOLUME
FROM picked p JOIN "flTechReturns" a ON a."SessionID" = p."SessionID"
GROUP BY a."TankID", a."FuelID";

WITH picked AS (
  SELECT FIRST 1 s."SessionID", s."SessionNum", s."StartDateTime", s."EndDateTime", s."Deleted", s."RegFault"
  FROM "sysSessions" s
  WHERE s."EndDateTime" > s."StartDateTime"
    AND s."EndDateTime" <= CURRENT_TIMESTAMP AND s."Deleted" = 0
  ORDER BY s."EndDateTime" DESC, s."SessionID" DESC
)
SELECT f."TankID" AS REGISTER_TANK, f."FuelID" AS FUEL_ID, f."DocTypeID" AS DOC_TYPE,
       y."Name" AS DOC_KIND, COUNT(*) AS MOVEMENT_COUNT, SUM(f."Volume") AS REGISTER_VOLUME
FROM picked p JOIN "rgFuels" f ON f."SessionID" = p."SessionID"
LEFT JOIN "sysDocTypes" y ON y."DocTypeID" = f."DocTypeID"
GROUP BY f."TankID", f."FuelID", f."DocTypeID", y."Name";

WITH picked AS (
  SELECT FIRST 1 s."SessionID", s."SessionNum", s."StartDateTime", s."EndDateTime", s."Deleted", s."RegFault"
  FROM "sysSessions" s
  WHERE s."EndDateTime" > s."StartDateTime"
    AND s."EndDateTime" <= CURRENT_TIMESTAMP AND s."Deleted" = 0
  ORDER BY s."EndDateTime" DESC, s."SessionID" DESC
)
SELECT h."Status" AS SHOP_HEAD_STATUS, h."IsReturn" AS RETURN_FLAG,
       b."Name" AS FLAG_NAME, h."StorageID" AS STORAGE_ID, h."PaymentModeID" AS PAY_MODE,
       COUNT(*) AS HEADER_COUNT, SUM(h."AmountCash") AS HEADER_CASH,
       SUM(h."AmountCashless") AS HEADER_NONCASH, SUM(h."AmountDiscount") AS HEADER_DISCOUNT,
       SUM(h."AmountBonuses") AS HEADER_BONUSES
FROM picked p JOIN "trFastTradeH" h ON h."SessionID" = p."SessionID"

LEFT JOIN "dcBooleans" b ON b."BooleanID" = h."IsReturn"
GROUP BY h."Status", h."IsReturn", b."Name", h."StorageID", h."PaymentModeID";

WITH picked AS (
  SELECT FIRST 1 s."SessionID", s."SessionNum", s."StartDateTime", s."EndDateTime", s."Deleted", s."RegFault"
  FROM "sysSessions" s
  WHERE s."EndDateTime" > s."StartDateTime"
    AND s."EndDateTime" <= CURRENT_TIMESTAMP AND s."Deleted" = 0
  ORDER BY s."EndDateTime" DESC, s."SessionID" DESC
)
SELECT h."Status" AS SHOP_LINE_STATUS, h."IsReturn" AS RETURN_FLAG,
       b."Name" AS FLAG_NAME, h."StorageID" AS STORAGE_ID, h."PaymentModeID" AS PAY_MODE,
       COUNT(*) AS LINE_COUNT, COUNT(DISTINCT h."FastTradeHID") AS CHECKS_WITH_LINES,
       SUM(d."Amount") AS LINE_AMOUNT, SUM(d."Total") AS LINE_TOTAL,
       SUM(d."NdsAmount") AS LINE_TAX
FROM picked p JOIN "trFastTradeH" h ON h."SessionID" = p."SessionID"
JOIN "trFastTradeD" d ON d."FastTradeHID" = h."FastTradeHID"
LEFT JOIN "dcBooleans" b ON b."BooleanID" = h."IsReturn"
GROUP BY h."Status", h."IsReturn", b."Name", h."StorageID", h."PaymentModeID";

SELECT 'SHIFT_CHECK_COMPLETE' AS EXPORT_STATUS FROM RDB$DATABASE;
ROLLBACK;
QUIT;
