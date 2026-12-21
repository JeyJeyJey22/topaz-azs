SET BAIL ON;
SET LIST ON;
SET COUNT OFF;
SET TRANSACTION READ ONLY NO WAIT ISOLATION LEVEL SNAPSHOT;

SELECT s."SessionID" AS CHECK_SESSION_ID, s."SessionNum" AS SHIFT_NUMBER,
       s."StartDateTime" AS SHIFT_START, s."EndDateTime" AS SHIFT_END
FROM "sysSessions" s WHERE s."SessionID" IN (250,289) ORDER BY 1;

-- Hypothesis: rgCashes.DocID matches flOrders.OrderID for type 6.
-- Aggregate entries before joining so the amount of an order is counted once.
WITH cash_rows AS (
 SELECT c."DocID" AS order_key, COUNT(*) AS entry_n,
        MIN(c."CashID") AS min_cash, MAX(c."CashID") AS max_cash,
        SUM(c."Amount") AS net_amount,
        SUM(CASE WHEN c."Amount" > 0 THEN c."Amount" ELSE 0 END) AS credit_total,
        SUM(CASE WHEN c."Amount" < 0 THEN c."Amount" ELSE 0 END) AS debit_total
 FROM "rgCashes" c
 WHERE c."SessionID" = 289 AND c."DocTypeID" = 6
 GROUP BY c."DocID"
)
SELECT o."PaymentModeID" AS MODE_ID, x.min_cash AS MIN_CASH_ID, x.max_cash AS MAX_CASH_ID,
       COUNT(*) AS ORDER_COUNT, SUM(o."Amount") AS ORDERS_SUM,
       COUNT(x.order_key) AS MATCHED_COUNT, SUM(x.entry_n) AS ENTRY_COUNT,
       SUM(x.credit_total) AS POSITIVE_SUM, SUM(x.debit_total) AS NEGATIVE_SUM,
       SUM(x.net_amount) AS REGISTER_NET,
       SUM(CASE WHEN x.net_amount = o."Amount" THEN 1 ELSE 0 END) AS EXACT_COUNT
FROM "flOrders" o LEFT JOIN cash_rows x ON x.order_key = o."OrderID"
WHERE o."SessionID" = 289
GROUP BY o."PaymentModeID", x.min_cash, x.max_cash ORDER BY 1;

SELECT COUNT(*) AS UNMATCHED_REGISTER_ROWS
FROM "rgCashes" c LEFT JOIN "flOrders" o
  ON o."SessionID" = c."SessionID" AND o."OrderID" = c."DocID"
WHERE c."SessionID" = 289 AND c."DocTypeID" = 6 AND o."OrderID" IS NULL;

SELECT o."PaymentModeID" AS DIFFERENCE_MODE, o."TankID" AS TANK_ID,
       o."VolumeOrdered" AS REQUESTED, o."Volume" AS RECORDED, o."Price" AS UNIT_PRICE,
       o."Amount" AS ORDER_AMOUNT, o."AmountCash" AS CASH_FIELD,
       o."AmountCashless" AS NONCASH_FIELD
FROM "flOrders" o WHERE o."SessionID" = 289
  AND (o."Amount" <> o."AmountCash" + o."AmountCashless" OR o."Volume" <> o."VolumeOrdered")
ORDER BY 1,2;

SELECT h."Status" AS SHOP_STATUS, h."IsReturn" AS RETURN_FLAG,
       h."PaymentModeID" AS SHOP_PAY_MODE, h."StorageID" AS SHOP_STORAGE,
       COUNT(*) AS SHOP_LINES, SUM(d."Total") AS SHOP_TOTAL,
       SUM(d."AmountCash") AS LINE_CASH, SUM(d."AmountCashless") AS LINE_NONCASH,
       SUM(d."AmountDiscount") AS LINE_DISCOUNT, SUM(d."AmountBonuses") AS LINE_BONUSES
FROM "trFastTradeH" h JOIN "trFastTradeD" d ON d."FastTradeHID" = h."FastTradeHID"
WHERE h."SessionID" = 250
GROUP BY h."Status", h."IsReturn", h."PaymentModeID", h."StorageID";

-- A matching document number alone is inconclusive. Keep document types separate.
SELECT c."DocTypeID" AS SHOP_CASH_TYPE, y."Name" AS TYPE_NAME,
       COUNT(*) AS CASH_ROWS_250, SUM(c."Amount") AS CASH_NET_250
FROM "rgCashes" c JOIN "trFastTradeH" h ON h."FastTradeHID" = c."DocID" AND h."SessionID" = c."SessionID"
LEFT JOIN "sysDocTypes" y ON y."DocTypeID" = c."DocTypeID"
WHERE c."SessionID" = 250
GROUP BY c."DocTypeID", y."Name";

SELECT r."DocTypeID" AS STOCK_DOC_TYPE, y."Name" AS STOCK_DOC_NAME,
       COUNT(*) AS STOCK_ROWS, COUNT(DISTINCT d."FastTradeDID") AS MATCHED_LINES,
       SUM(CASE WHEN r."Quantity" < 0 THEN 1 ELSE 0 END) AS NEGATIVE_ROWS
FROM "trFastTradeH" h JOIN "trFastTradeD" d ON d."FastTradeHID" = h."FastTradeHID"
JOIN "rgItemRests" r ON r."DocID" = h."FastTradeHID" AND r."StorageID" = h."StorageID"
 AND r."ItemID" = d."ItemID" AND r."DocPositionID" = d."FastTradeDID"
LEFT JOIN "sysDocTypes" y ON y."DocTypeID" = r."DocTypeID"
WHERE h."SessionID" = 250 GROUP BY r."DocTypeID", y."Name";

SELECT 'LINK_CHECK_COMPLETE' AS EXPORT_STATUS FROM RDB$DATABASE;
ROLLBACK;
QUIT;
