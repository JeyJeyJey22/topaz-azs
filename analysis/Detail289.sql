SET BAIL ON;
SET LIST ON;
SET COUNT OFF;
SET TRANSACTION READ ONLY NO WAIT ISOLATION LEVEL SNAPSHOT;

SELECT s."SessionID" AS CHECK_SESSION_ID, s."SessionNum" AS SHIFT_NUMBER,
       s."StartDateTime" AS SHIFT_START, s."EndDateTime" AS SHIFT_END
FROM "sysSessions" s WHERE s."SessionID" = 289 AND s."SessionNum" = 289;

SELECT o."PaymentModeID" AS PAY_CODE, m."Name" AS PAY_NAME, o."StatusOrder" AS FUEL_STATUS,
       o."TankID" AS TANK_ID, o."Price" AS ORDER_PRICE, o."PricePump" AS PUMP_PRICE,
       COUNT(*) AS ORDER_COUNT, SUM(o."VolumeOrdered") AS REQUESTED,
       SUM(o."Volume") AS RECORDED, SUM(o."Amount") AS ORDER_AMOUNT,
       SUM(o."AmountCash") AS CASH_AMOUNT, SUM(o."AmountCashless") AS NONCASH_AMOUNT,
       SUM(CASE WHEN o."VolumeOrdered" <> o."Volume" THEN 1 ELSE 0 END) AS VOL_DIFF_COUNT,
       SUM(CASE WHEN o."Amount" <> o."AmountCash" + o."AmountCashless" THEN 1 ELSE 0 END) AS PAY_DIFF_COUNT
FROM "flOrders" o LEFT JOIN "dcPaymentModes" m ON m."PaymentModeID" = o."PaymentModeID"
WHERE o."SessionID" = 289
GROUP BY o."PaymentModeID", m."Name", o."StatusOrder", o."TankID", o."Price", o."PricePump"
ORDER BY 1,4;

SELECT c."DocTypeID" AS CASH_DOC_TYPE, y."Name" AS DOC_KIND, c."CashID" AS CASH_ID,
       COUNT(*) AS ENTRY_COUNT, SUM(c."Amount") AS REGISTER_AMOUNT
FROM "rgCashes" c LEFT JOIN "sysDocTypes" y ON y."DocTypeID" = c."DocTypeID"
WHERE c."SessionID" = 289
GROUP BY c."DocTypeID", y."Name", c."CashID";

SELECT t."TankID" AS TANK_ID_289, t."TankNum" AS SHIFT_TANK_NUMBER,
       t."IsAccessible" AS SHIFT_ACCESS, a."IsVisibleInPanel" AS VISIBLE_NOW,
       a."Deleted" AS DELETED_NOW
FROM "flSesTanks" t LEFT JOIN "dcTanks" a ON a."TankID" = t."TankID"
WHERE t."SessionID" = 289 ORDER BY t."TankNum";

SELECT COUNT(*) AS SHOP_HEADERS_289 FROM "trFastTradeH" h WHERE h."SessionID" = 289;

WITH picked AS (
  SELECT FIRST 1 s."SessionID", s."SessionNum", s."StartDateTime", s."EndDateTime", s."RegFault"
  FROM "sysSessions" s
  WHERE s."Deleted" = 0 AND s."EndDateTime" > s."StartDateTime"
    AND s."EndDateTime" <= CURRENT_TIMESTAMP
    AND EXISTS (SELECT 1 FROM "trFastTradeH" z WHERE z."SessionID" = s."SessionID")
  ORDER BY s."EndDateTime" DESC, s."SessionID" DESC
)
SELECT p."SessionID" AS SHOP_SESSION_ID, p."SessionNum" AS SHOP_SHIFT_NUMBER,
       p."StartDateTime" AS SHOP_START, p."EndDateTime" AS SHOP_END,
       p."RegFault" AS SHOP_FAULT_FLAG FROM picked p;

WITH picked AS (
  SELECT FIRST 1 s."SessionID", s."SessionNum", s."StartDateTime", s."EndDateTime", s."RegFault"
  FROM "sysSessions" s
  WHERE s."Deleted" = 0 AND s."EndDateTime" > s."StartDateTime"
    AND s."EndDateTime" <= CURRENT_TIMESTAMP
    AND EXISTS (SELECT 1 FROM "trFastTradeH" z WHERE z."SessionID" = s."SessionID")
  ORDER BY s."EndDateTime" DESC, s."SessionID" DESC
)
SELECT h."Status" AS SHOP_HEAD_STATUS, h."IsReturn" AS RETURN_FLAG,
       b."Name" AS FLAG_NAME, h."StorageID" AS STORAGE_ID, h."PaymentModeID" AS PAY_MODE, m."Name" AS PAY_NAME,
       COUNT(*) AS HEADER_COUNT, SUM(h."AmountCash") AS HEADER_CASH,
       SUM(h."AmountCashless") AS HEADER_NONCASH, SUM(h."AmountDiscount") AS HEADER_DISCOUNT,
       SUM(h."AmountBonuses") AS HEADER_BONUSES
FROM picked p JOIN "trFastTradeH" h ON h."SessionID" = p."SessionID"

LEFT JOIN "dcPaymentModes" m ON m."PaymentModeID" = h."PaymentModeID"
LEFT JOIN "dcBooleans" b ON b."BooleanID" = h."IsReturn"
GROUP BY h."Status", h."IsReturn", b."Name", h."StorageID", h."PaymentModeID", m."Name";

WITH picked AS (
  SELECT FIRST 1 s."SessionID", s."SessionNum", s."StartDateTime", s."EndDateTime", s."RegFault"
  FROM "sysSessions" s
  WHERE s."Deleted" = 0 AND s."EndDateTime" > s."StartDateTime"
    AND s."EndDateTime" <= CURRENT_TIMESTAMP
    AND EXISTS (SELECT 1 FROM "trFastTradeH" z WHERE z."SessionID" = s."SessionID")
  ORDER BY s."EndDateTime" DESC, s."SessionID" DESC
)
SELECT h."Status" AS SHOP_LINE_STATUS, h."IsReturn" AS RETURN_FLAG,
       b."Name" AS FLAG_NAME, h."StorageID" AS STORAGE_ID, h."PaymentModeID" AS PAY_MODE, m."Name" AS PAY_NAME,
       COUNT(*) AS LINE_COUNT, COUNT(DISTINCT h."FastTradeHID") AS CHECKS_WITH_LINES,
       SUM(d."Amount") AS LINE_AMOUNT, SUM(d."Total") AS LINE_TOTAL,
       SUM(d."NdsAmount") AS LINE_TAX
FROM picked p JOIN "trFastTradeH" h ON h."SessionID" = p."SessionID"
JOIN "trFastTradeD" d ON d."FastTradeHID" = h."FastTradeHID"
LEFT JOIN "dcPaymentModes" m ON m."PaymentModeID" = h."PaymentModeID"
LEFT JOIN "dcBooleans" b ON b."BooleanID" = h."IsReturn"
GROUP BY h."Status", h."IsReturn", b."Name", h."StorageID", h."PaymentModeID", m."Name";

SELECT 'DETAIL_COMPLETE' AS EXPORT_STATUS FROM RDB$DATABASE;
ROLLBACK;
QUIT;
