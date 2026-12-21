# Справочник структуры ТОПАЗ-АЗС

Firebird 2.5.2 · 115 таблиц · 1 245 полей · 205 внешних ключей · 23 процедуры · 398 триггеров

Источник — topaz-schema.txt. Имена сохраняют регистр. В SQL заключайте их в двойные кавычки. Типы показаны по системным кодам. Для NUMERIC известен масштаб, точность не выгружена. Длина в байтах не равна количеству символов. «Да» в столбце обязательности соответствует флагу поля. Знак «—» означает отсутствие этого флага. У составных ключей порядок столбцов в исходном отчёте не указан. Перечень ограничений не включает отдельные индексы.

## Таблицы

[ProgConfig](#progconfig) · [cmCashOut](#cmcashout) · [cmCashReceipt](#cmcashreceipt) · [cmDebtRestD](#cmdebtrestd) · [cmDebtRestH](#cmdebtresth) · [cmSesCashes](#cmsescashes) · [dcAdditiveFormulas](#dcadditiveformulas) · [dcAgentExclusions](#dcagentexclusions) · [dcAgentTypes](#dcagenttypes) · [dcAgents](#dcagents) · [dcBooleans](#dcbooleans) · [dcCalibTables](#dccalibtables) · [dcCashes](#dccashes) · [dcDiscountTypes](#dcdiscounttypes) · [dcDrivers](#dcdrivers) · [dcDucts](#dcducts) · [dcDuctsSchemeAdditive](#dcductsschemeadditive) · [dcDuctsSchemeTanks](#dcductsschemetanks) · [dcDuctsSchemes](#dcductsschemes) · [dcFirms](#dcfirms) · [dcFuelUnits](#dcfuelunits) · [dcFuels](#dcfuels) · [dcGasPosts](#dcgasposts) · [dcHoses](#dchoses) · [dcItemCodes](#dcitemcodes) · [dcItemPrices](#dcitemprices) · [dcItemSets](#dcitemsets) · [dcItemUnits](#dcitemunits) · [dcItems](#dcitems) · [dcItemsGrps](#dcitemsgrps) · [dcLimitActionsTypes](#dclimitactionstypes) · [dcNds](#dcnds) · [dcNp](#dcnp) · [dcPartners](#dcpartners) · [dcPartnersGrps](#dcpartnersgrps) · [dcPaymentModes](#dcpaymentmodes) · [dcPrices](#dcprices) · [dcPumps](#dcpumps) · [dcStorages](#dcstorages) · [dcTanks](#dctanks) · [dcUnits](#dcunits) · [dcWOOrders](#dcwoorders) · [flDecrees](#fldecrees) · [flDosePass](#fldosepass) · [flGasOrders](#flgasorders) · [flInDuctOrders](#flinductorders) · [flInDuctOrdersExtInfo](#flinductordersextinfo) · [flInDuctSensorReadings](#flinductsensorreadings) · [flLockHoses](#fllockhoses) · [flLossRetirement](#fllossretirement) · [flOrders](#florders) · [flOrdersExtInfo](#flordersextinfo) · [flOutDuctOrders](#floutductorders) · [flOutDuctOrdersExtInfo](#floutductordersextinfo) · [flOutDuctSensorReadings](#floutductsensorreadings) · [flRecepts](#flrecepts) · [flSesDucts](#flsesducts) · [flSesHoses](#flseshoses) · [flSesTanks](#flsestanks) · [flSurplusPosting](#flsurplusposting) · [flTankLevelEvents](#fltanklevelevents) · [flTechReturns](#fltechreturns) · [ipNPOrders](#ipnporders) · [ipRemitPackets](#ipremitpackets) · [mtVerificationD](#mtverificationd) · [mtVerificationH](#mtverificationh) · [rgCardRests](#rgcardrests) · [rgCashes](#rgcashes) · [rgCoupons](#rgcoupons) · [rgDCWebOfficeTransaction](#rgdcwebofficetransaction) · [rgDebts](#rgdebts) · [rgFuels](#rgfuels) · [rgItemRests](#rgitemrests) · [rgItemRestsChange](#rgitemrestschange) · [rgLimits](#rglimits) · [rgOEMediaTransaction](#rgoemediatransaction) · [rgOfficeBonuses](#rgofficebonuses) · [rgSpasiboTransaction](#rgspasibotransaction) · [syncData](#syncdata) · [syncGlobalErrors](#syncglobalerrors) · [sysComponentVersions](#syscomponentversions) · [sysConsts](#sysconsts) · [sysDataChangeLogTables](#sysdatachangelogtables) · [sysDataChangeLogs](#sysdatachangelogs) · [sysDataChangeTypes](#sysdatachangetypes) · [sysDescriptions](#sysdescriptions) · [sysDocTypes](#sysdoctypes) · [sysDuctTypes](#sysducttypes) · [sysEventCategores](#syseventcategores) · [sysEvents](#sysevents) · [sysExportExceptions](#sysexportexceptions) · [sysFFDItemSigns](#sysffditemsigns) · [sysLocalSessions](#syslocalsessions) · [sysModules](#sysmodules) · [sysSessions](#syssessions) · [sysUsers](#sysusers) · [sysUsersLaw](#sysuserslaw) · [sysWorkbenchTypes](#sysworkbenchtypes) · [sysWorkbenchs](#sysworkbenchs) · [trFastTradeD](#trfasttraded) · [trFastTradeH](#trfasttradeh) · [trInActD](#trinactd) · [trInActH](#trinacth) · [trInBillD](#trinbilld) · [trInBillH](#trinbillh) · [trItemRestD](#tritemrestd) · [trItemRestH](#tritemresth) · [trMoveItemD](#trmoveitemd) · [trMoveItemH](#trmoveitemh) · [trOutActD](#troutactd) · [trOutActH](#troutacth) · [trOutBillD](#troutbilld) · [trOutBillH](#troutbillh) · [trPostponedItem](#trpostponeditem) · [trSesItemPrices](#trsesitemprices)

[Процедуры](#procedures)

## ProgConfig

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| Name | VARCHAR | 200 | Да | PRIMARY KEY PK_ProgConfig |
| BoolValue | INTEGER | 4 | — |  |
| IntegerValue | INTEGER | 4 | — |  |
| Description | VARCHAR | 4004 | — |  |
| StringValue | VARCHAR | 200 | — |  |

## cmCashOut

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| CashOutID | INTEGER | 4 | Да | PRIMARY KEY cmCashOutPK |
| SessionID | INTEGER | 4 | Да | → sysSessions.SessionID |
| Instant | TIMESTAMP | 8 | Да |  |
| CashID | INTEGER | 4 | Да | → dcCashes.CashID |
| Amount | NUMERIC(?, 2) | 8 | Да |  |
| Remark | VARCHAR | 2000 | Да |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- cmCashOutIDTr (1)
- cmCashOutUpdateCashesTr (114)

## cmCashReceipt

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| CashReceiptID | INTEGER | 4 | Да | PRIMARY KEY cmCashReceiptPK |
| SessionID | INTEGER | 4 | Да | → sysSessions.SessionID |
| Instant | TIMESTAMP | 8 | Да |  |
| CashID | INTEGER | 4 | Да | → dcCashes.CashID |
| Amount | NUMERIC(?, 2) | 8 | Да |  |
| Remark | VARCHAR | 2000 | Да |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- cmCashReceiptIDTr (1)
- cmCashReceiptUpdateCashesTr (114)

## cmDebtRestD

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| DebtRestDID | INTEGER | 4 | — | PRIMARY KEY cmDebtRestD_PK |
| DebtRestHID | INTEGER | 4 | Да | → cmDebtRestH.DebtRestHID |
| PartnerID | INTEGER | 4 | Да | → dcPartners.PartnerID |
| IsCredit | INTEGER | 4 | Да |  |
| Amount | NUMERIC(?, 2) | 8 | Да |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- cmDebtRestDDataChangeLog (114)
- cmDebtRestDGenID (1)
- cmDebtRestDLockID (3)

## cmDebtRestH

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| DebtRestHID | INTEGER | 4 | Да | PRIMARY KEY cmDebtRestH_PK |
| NDoc | INTEGER | 4 | Да |  |
| DateDoc | TIMESTAMP | 8 | Да |  |
| Rem | VARCHAR | 2000 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- cmDebtRestHAIUD (114)
- cmDebtRestHBI (1)
- cmDebtRestHDataChangeLog (114)
- cmDebtRestHGenID (1)
- cmDebtRestHLockID (3)

## cmSesCashes

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| SesCashID | INTEGER | 4 | Да | PRIMARY KEY cmSesCashesPK |
| SessionID | INTEGER | 4 | Да | → sysSessions.SessionID |
| CashID | INTEGER | 4 | Да | → dcCashes.CashID |
| Name | VARCHAR | 200 | Да |  |
| ExtCode | VARCHAR | 60 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- cmSesCashesIDTr (1)

## dcAdditiveFormulas

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| AdditiveFormulaID | INTEGER | 4 | Да | PRIMARY KEY PK_dcAdditiveFormulas |
| Name | VARCHAR | 200 | Да |  |
| FullName | VARCHAR | 400 | Да |  |
| FuelID | INTEGER | 4 | — | → dcFuels.FuelID |
| AdditiveNum | SMALLINT | 2 | Да |  |
| Ratio | NUMERIC(?, 4) | 8 | Да |  |
| ExtCode | VARCHAR | 60 | — |  |
| Deleted | INTEGER | 4 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- dcAdditiveFormulas_AI0 (2)
- dcAdditiveFormulas_BI (1)

## dcAgentExclusions

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| AgentExclusionID | INTEGER | 4 | Да | PRIMARY KEY dcAgentExclusions_PK |
| AgentID | INTEGER | 4 | Да | → dcAgents.AgentID |
| FuelID | INTEGER | 4 | Да | → dcFuels.FuelID |
| DiscountValue | NUMERIC(?, 2) | 8 | Да |  |
| DiscountTypeID | INTEGER | 4 | Да | → dcDiscountTypes.DiscountTypeID |
| Limit | NUMERIC(?, 2) | 8 | Да |  |
| LimitPeriod | SMALLINT | 2 | Да |  |
| LimiAction | INTEGER | 4 | Да | → dcLimitActionsTypes.LimitActionsTypeID |
| CachePeriod | SMALLINT | 2 | Да |  |
| DiscountThreshold | NUMERIC(?, 2) | 8 | Да |  |
| Hash | CHAR | 32 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- dcAgentExclusionsGenHash (17)
- dcAgentExclusionsGenID (1)

## dcAgentTypes

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| AgentTypeID | INTEGER | 4 | Да | PRIMARY KEY INTEG_535 |
| Name | VARCHAR | 200 | Да |  |
| Hash | CHAR | 32 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- dcAgentTypesGenHash (17)

## dcAgents

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| AgentID | INTEGER | 4 | Да | PRIMARY KEY dcAgents_PK |
| Code | VARCHAR | 160 | — |  |
| PartnerID | INTEGER | 4 | Да | → dcPartners.PartnerID |
| AgentTypeID | INTEGER | 4 | Да | → dcAgentTypes.AgentTypeID |
| Name | VARCHAR | 200 | Да |  |
| Password | VARCHAR | 200 | Да |  |
| CarNumber | VARCHAR | 40 | Да |  |
| Enable | INTEGER | 4 | Да |  |
| FinalAgentDate | TIMESTAMP | 8 | — |  |
| VerifyFinalAgentDate | INTEGER | 4 | Да |  |
| DiscountValue | NUMERIC(?, 2) | 8 | Да |  |
| DiscountType | INTEGER | 4 | Да | → dcDiscountTypes.DiscountTypeID |
| Limit | NUMERIC(?, 2) | 8 | Да |  |
| LimitPeriod | SMALLINT | 2 | Да |  |
| LimitAction | INTEGER | 4 | Да | → dcLimitActionsTypes.LimitActionsTypeID |
| CachePeriod | SMALLINT | 2 | Да |  |
| DiscountThreshold | NUMERIC(?, 2) | 8 | Да |  |
| UseLimitDefault | INTEGER | 4 | Да |  |
| UseDiscountDefault | INTEGER | 4 | — |  |
| Hash | CHAR | 32 | — |  |
| ExtCode | VARCHAR | 60 | — |  |
| CarName | VARCHAR | 200 | — |  |
| ExternalOwner | INTEGER | 4 | Да |  |
| ExternalID | INTEGER | 4 | Да |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- dcAgentsConstsCheck (5)
- dcAgentsGenHash (17)
- dcAgentsGenID (1)
- dcAgents_BIU10 (17)

## dcBooleans

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| BooleanID | INTEGER | 4 | Да | PRIMARY KEY dcBooleans_PK |
| Name | VARCHAR | 200 | Да |  |
| Rem | VARCHAR | 2000 | — |  |
| Hash | CHAR | 32 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- dcBooleansConstsCheck (5)
- dcBooleansDataChangeLog (114)
- dcBooleansGenHash (17)
- dcBooleansGenID (1)
- dcBooleansLock (113)
- dcBooleansLockID (3)
- dcBooleansSysLock (27)

## dcCalibTables

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| TankID | INTEGER | 4 | Да | PRIMARY KEY dcCalibTables_PK, → dcTanks.TankID |
| Level | INTEGER | 4 | Да | PRIMARY KEY dcCalibTables_PK |
| Volume | NUMERIC(?, 2) | 8 | Да |  |

## dcCashes

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| CashID | INTEGER | 4 | Да | PRIMARY KEY dcCashes_PK |
| Name | VARCHAR | 200 | Да |  |
| Rem | VARCHAR | 2000 | — |  |
| Hash | CHAR | 32 | — |  |
| ExtCode | VARCHAR | 60 | — |  |
| Deleted | INTEGER | 4 | Да |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- dcCashesCheckSesCashe (2)
- dcCashesConstsCheck (5)
- dcCashesDataChangeLog (114)
- dcCashesGenHash (17)
- dcCashesGenID (1)
- dcCashesLockID (3)
- dcCashesSessionLockTr (1) · отключён
- dcCashesSysLock (27)

## dcDiscountTypes

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| DiscountTypeID | INTEGER | 4 | Да | PRIMARY KEY INTEG_536 |
| Name | VARCHAR | 200 | Да |  |
| Hash | CHAR | 32 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- dcDiscountTypesGenHash (17)

## dcDrivers

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| DriverID | INTEGER | 4 | Да | PRIMARY KEY INTEG_689 |
| NameFull | VARCHAR | 400 | Да |  |
| NameLite | VARCHAR | 200 | Да |  |
| CardCode | VARCHAR | 160 | Да |  |
| Note | VARCHAR | 600 | Да |  |
| ExtCode | VARCHAR | 60 | — |  |
| ExternalID | INTEGER | 4 | Да |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- dcDriversGenDriverIDTrigger (1)

## dcDucts

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| DuctID | INTEGER | 4 | Да | PRIMARY KEY INTEG_537 |
| Number | SMALLINT | 2 | Да |  |
| DuctTypeID | INTEGER | 4 | Да | → sysDuctTypes.DuctTypeID |
| DeviceGUID | VARCHAR | 38 | — |  |
| Hash | CHAR | 32 | — |  |
| Deleted | INTEGER | 4 | Да |  |
| TankID | INTEGER | 4 | Да |  |
| Address | SMALLINT | 2 | Да |  |
| Adder | NUMERIC(?, 2) | 8 | Да |  |
| AdderOffset | NUMERIC(?, 2) | 8 | Да |  |
| AdderSize | INTEGER | 4 | Да |  |
| FlapAddress | SMALLINT | 2 | Да |  |
| MassAdder | NUMERIC(?, 2) | 8 | Да |  |
| MassAdderOffset | NUMERIC(?, 2) | 8 | Да |  |
| SpecialityCode | VARCHAR | 160 | Да |  |
| SerialNumber | VARCHAR | 160 | Да |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- dcDuctsGenHash (17)
- dcDuctsGenID (1)
- dcDuctsGenNumber (17)
- dcDuctsLockID (3)
- dcDuctsNumberDuctTypeIDUNQ (17)
- dcDuctsSessionLockTr (1)
- dcDuctsUpdateSesDuctsTr (4)

## dcDuctsSchemeAdditive

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| DuctsSchemeAdditiveID | INTEGER | 4 | Да | PRIMARY KEY PK_dcDuctsSchemeAdditive |
| DuctsSchemesID | INTEGER | 4 | Да | → dcDuctsSchemes.DuctsSchemesID |
| AdditiveFormulaID | INTEGER | 4 | — | → dcAdditiveFormulas.AdditiveFormulaID |
| Enable | INTEGER | 4 | — |  |
| Deleted | INTEGER | 4 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- dcDuctsSchemeAdditive_BI (1)

## dcDuctsSchemeTanks

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| DuctsSchemeTanksID | INTEGER | 4 | Да | PRIMARY KEY PK_dcDuctsSchemeTanks |
| DuctsSchemesID | INTEGER | 4 | Да | → dcDuctsSchemes.DuctsSchemesID |
| TankID | INTEGER | 4 | — | → dcTanks.TankID |
| Enable | INTEGER | 4 | — |  |
| Deleted | INTEGER | 4 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- dcDuctsSchemeTanks_BI (1)

## dcDuctsSchemes

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| DuctsSchemesID | INTEGER | 4 | Да | PRIMARY KEY PK_dcDuctsSchemes |
| Name | VARCHAR | 200 | Да |  |
| Rem | VARCHAR | 2000 | — |  |
| NumScheme | SMALLINT | 2 | — |  |
| DuctID | INTEGER | 4 | — | → dcDucts.DuctID |
| ExtCode | VARCHAR | 60 | — |  |
| Deleted | INTEGER | 4 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- dcDuctsSchemes_AI0 (2)
- dcDuctsSchemes_BI (1)

## dcFirms

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| FirmID | INTEGER | 4 | Да | PRIMARY KEY dcFirms_PK |
| Name | VARCHAR | 200 | Да |  |
| FullName | VARCHAR | 200 | — |  |
| LegalAddress | VARCHAR | 400 | — |  |
| RealAddress | VARCHAR | 400 | — |  |
| Inn | VARCHAR | 48 | — |  |
| Rem | VARCHAR | 2000 | — |  |
| Hash | CHAR | 32 | — |  |
| ExtCode | VARCHAR | 60 | — |  |
| BankName | VARCHAR | 200 | — |  |
| BankAddress | VARCHAR | 400 | — |  |
| LoroAccount | VARCHAR | 80 | — |  |
| Account | VARCHAR | 80 | — |  |
| OKPO | VARCHAR | 32 | — |  |
| BIC | VARCHAR | 36 | — |  |
| KPP | VARCHAR | 36 | — |  |
| synchronizationId | VARCHAR | 144 | — |  |
| modifyDate | BIGINT | 8 | — |  |
| synchronizationDate | TIMESTAMP | 8 | — |  |
| ExtUserData | BLOB | 8 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- dcFirmsBU (3)
- dcFirmsConstsCheck (5)
- dcFirmsDataChangeLog (114)
- dcFirmsGenHash (17)
- dcFirmsGenID (1)
- dcFirmsLockID (3)
- dcFirmsSysLock (27)

## dcFuelUnits

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| FuelUnitID | INTEGER | 4 | — | PRIMARY KEY dcFuelUnits_PK |
| Name | VARCHAR | 200 | Да |  |
| FullName | VARCHAR | 200 | Да |  |
| Rem | VARCHAR | 2000 | — |  |
| Hash | CHAR | 32 | — |  |
| ExtCode | VARCHAR | 60 | — |  |
| synchronizationId | VARCHAR | 144 | — |  |
| createOfficeDate | BIGINT | 8 | — |  |
| createAzsDate | TIMESTAMP | 8 | — |  |
| modifyDate | BIGINT | 8 | — |  |
| synchronizationState | SMALLINT | 2 | — |  |
| synchronizationDate | TIMESTAMP | 8 | — |  |
| synchronizationType | SMALLINT | 2 | — |  |
| Deleted | INTEGER | 4 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- dcFuelUnitsBU (3)
- dcFuelUnitsConstsCheck (5)
- dcFuelUnitsDataChangeLog (114)
- dcFuelUnitsGenHash (17)
- dcFuelUnitsGenID (1)
- dcFuelUnitsLockID (3)
- dcFuelUnitsSysLock (27) · отключён

## dcFuels

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| FuelID | INTEGER | 4 | Да | PRIMARY KEY dcFuels_PK |
| Name | VARCHAR | 52 | Да |  |
| Price | NUMERIC(?, 2) | 8 | Да |  |
| HotKey | SMALLINT | 2 | Да |  |
| Color | INTEGER | 4 | Да |  |
| RegSection | SMALLINT | 2 | Да |  |
| Hash | CHAR | 32 | — |  |
| Deleted | INTEGER | 4 | Да |  |
| ExtCode | VARCHAR | 60 | — |  |
| FullName | VARCHAR | 200 | Да |  |
| FuelUnitID | INTEGER | 4 | — |  |
| synchronizationId | VARCHAR | 144 | — |  |
| createOfficeDate | BIGINT | 8 | — |  |
| createAzsDate | TIMESTAMP | 8 | — |  |
| modifyDate | BIGINT | 8 | — |  |
| synchronizationState | SMALLINT | 2 | — |  |
| synchronizationDate | TIMESTAMP | 8 | — |  |
| synchronizationType | SMALLINT | 2 | — |  |
| FFDItemSignID | INTEGER | 4 | Да | → sysFFDItemSigns.ItemSignID |
| NdsID | INTEGER | 4 | Да | → dcNds.NdsID |

Триггеры и их коды RDB$TRIGGER_TYPE

- dcFuelsCheckNameLenth (17)
- dcFuelsGenFullNameTr (17)
- dcFuelsGenHash (17)
- dcFuelsGenHotKeyTr (17)
- dcFuelsGenID (1)
- dcFuelsLockID (3)
- dcFuelsUpdateTr (3)
- dcTrFuelsCheckRef (3)

## dcGasPosts

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| GasPostID | INTEGER | 4 | Да | PRIMARY KEY dcGasPostsPK |
| Num | SMALLINT | 2 | Да |  |
| Deleted | INTEGER | 4 | Да |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- dcGasPostsGasPostNumberTr (1)
- dcGasPostsIDTr (1)
- dcGasPostsNumUnqTr (17)

## dcHoses

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| HoseID | INTEGER | 4 | Да | PRIMARY KEY dcHoses_PK |
| PumpID | INTEGER | 4 | Да | → dcPumps.PumpID |
| TankID | INTEGER | 4 | Да | → dcTanks.TankID |
| Num | SMALLINT | 2 | Да |  |
| Adder | NUMERIC(?, 2) | 8 | Да |  |
| NumInPump | SMALLINT | 2 | Да |  |
| Address | SMALLINT | 2 | Да |  |
| Discrete | NUMERIC(?, 2) | 2 | Да |  |
| AdderOffset | NUMERIC(?, 2) | 8 | Да |  |
| Deleted | INTEGER | 4 | Да |  |
| AdderSize | INTEGER | 4 | Да |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- dcHoseLockID (3)
- dcHosesGenID (1)
- dcHosesPostEventChangeTank (4)
- dcHosesSessionLockTr (1)
- dcHosesTrUpdateSesHoses (4)

## dcItemCodes

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| ItemCodeID | INTEGER | 4 | Да | PRIMARY KEY PK_dcItemCodes |
| ItemID | INTEGER | 4 | — | → dcItems.ItemID |
| ItemCode | VARCHAR | 160 | — |  |
| synchronizationId | VARCHAR | 144 | — |  |
| createOfficeDate | BIGINT | 8 | — |  |
| createAzsDate | TIMESTAMP | 8 | — |  |
| modifyDate | BIGINT | 8 | — |  |
| synchronizationState | SMALLINT | 2 | — |  |
| synchronizationDate | TIMESTAMP | 8 | — |  |
| synchronizationType | SMALLINT | 2 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- dcItemCodesLockID (3)
- dcItemCodes_AIUD (114)
- dcItemCodes_BI (1)

## dcItemPrices

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| ItemPriceID | INTEGER | 4 | — | PRIMARY KEY dcItemPrices_PK |
| ItemID | INTEGER | 4 | Да | → dcItems.ItemID |
| PriceID | INTEGER | 4 | Да | → dcPrices.PriceID |
| Value | NUMERIC(?, 2) | 8 | Да |  |
| Hash | CHAR | 32 | — |  |
| synchronizationId | VARCHAR | 144 | — |  |
| createOfficeDate | BIGINT | 8 | — |  |
| createAzsDate | TIMESTAMP | 8 | — |  |
| modifyDate | BIGINT | 8 | — |  |
| synchronizationState | SMALLINT | 2 | — |  |
| synchronizationDate | TIMESTAMP | 8 | — |  |
| synchronizationType | SMALLINT | 2 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- dcItemPricesAD (6)
- dcItemPricesAIU (18)
- dcItemPricesBIU (17)
- dcItemPricesConstsCheck (5)
- dcItemPricesDataChangeLog (114)
- dcItemPricesGenHash (17)
- dcItemPricesGenID (1)
- dcItemPricesLockID (3)
- dcItemPricesPriceIDCheck (17)

## dcItemSets

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| ItemSetID | INTEGER | 4 | Да | PRIMARY KEY PK_dcItemSets |
| OwnerID | INTEGER | 4 | — | → dcItems.ItemID |
| ItemID | INTEGER | 4 | — | → dcItems.ItemID |
| Quantity | NUMERIC(?, 3) | 8 | — |  |
| synchronizationId | VARCHAR | 144 | — |  |
| createOfficeDate | BIGINT | 8 | — |  |
| createAzsDate | TIMESTAMP | 8 | — |  |
| modifyDate | BIGINT | 8 | — |  |
| synchronizationState | SMALLINT | 2 | — |  |
| synchronizationDate | TIMESTAMP | 8 | — |  |
| synchronizationType | SMALLINT | 2 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- dcItemSetsDataChangeLog (114)
- dcItemSetsGenID (1)
- dcItemSetsItemIDTest (17)
- dcItemSetsLockID (3)
- dcItemSetsOwnerIDTest (1)
- dcItemSetsOwnerIsSet (26)

## dcItemUnits

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| ItemUnitID | INTEGER | 4 | Да | PRIMARY KEY dcItemUnits_PK |
| ItemID | INTEGER | 4 | Да | → dcItems.ItemID |
| UnitID | INTEGER | 4 | Да | → dcUnits.UnitID |
| Factor | NUMERIC(?, 2) | 8 | Да |  |
| Hash | CHAR | 32 | — |  |
| synchronizationId | VARCHAR | 144 | — |  |
| createOfficeDate | BIGINT | 8 | — |  |
| createAzsDate | TIMESTAMP | 8 | — |  |
| modifyDate | BIGINT | 8 | — |  |
| synchronizationState | SMALLINT | 2 | — |  |
| synchronizationDate | TIMESTAMP | 8 | — |  |
| synchronizationType | SMALLINT | 2 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- dcItemUnitsBaseUnitIDCheck (27)
- dcItemUnitsConstsCheck (5)
- dcItemUnitsDataChangeLog (114)
- dcItemUnitsGenHash (17)
- dcItemUnitsGenID (1)
- dcItemUnitsLockID (3)
- dcItemUnitsSysLock (27)
- dcItemUnitsUnitIDCheck (17)

## dcItems

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| ItemID | INTEGER | 4 | Да | PRIMARY KEY dcItems_PK |
| ItemsGrpID | INTEGER | 4 | Да | → dcItemsGrps.ItemsGrpID |
| Name | VARCHAR | 512 | Да |  |
| FullName | VARCHAR | 800 | Да |  |
| UnitID | INTEGER | 4 | Да | → dcUnits.UnitID |
| NpID | INTEGER | 4 | Да | → dcNp.NpID |
| NdsID | INTEGER | 4 | Да | → dcNds.NdsID |
| Rem | VARCHAR | 2000 | — |  |
| IsService | INTEGER | 4 | Да | → dcBooleans.BooleanID |
| ItemCode | VARCHAR | 160 | — |  |
| Hash | CHAR | 32 | — |  |
| FRDepartment | INTEGER | 4 | — |  |
| ExtCode | VARCHAR | 60 | — |  |
| Country | VARCHAR | 200 | — |  |
| IsSet | INTEGER | 4 | Да |  |
| synchronizationId | VARCHAR | 144 | — |  |
| createOfficeDate | BIGINT | 8 | — |  |
| createAzsDate | TIMESTAMP | 8 | — |  |
| modifyDate | BIGINT | 8 | — |  |
| synchronizationState | SMALLINT | 2 | — |  |
| synchronizationDate | TIMESTAMP | 8 | — |  |
| synchronizationType | SMALLINT | 2 | — |  |
| FFDItemSignID | INTEGER | 4 | Да | → sysFFDItemSigns.ItemSignID |
| IsMonitoringItem | INTEGER | 4 | Да |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- dcItemsAI (2)
- dcItemsAU (4)
- dcItemsBU (3)
- dcItemsConstsCheck (5)
- dcItemsDataChangeLog (114)
- dcItemsGenHash (17)
- dcItemsGenID (1)
- dcItemsGenIsSet (17)
- dcItemsIsServiceTest (3)
- dcItemsLockID (3)
- dcItemsSysLock (27)

## dcItemsGrps

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| ItemsGrpID | INTEGER | 4 | Да | PRIMARY KEY dcItemsGrps_PK |
| ParentID | INTEGER | 4 | Да |  |
| Name | VARCHAR | 200 | Да |  |
| Rem | VARCHAR | 2000 | — |  |
| Hash | CHAR | 32 | — |  |
| ExtCode | VARCHAR | 60 | — |  |
| PriceID | INTEGER | 4 | Да | → dcPrices.PriceID |
| synchronizationId | VARCHAR | 144 | — |  |
| createOfficeDate | BIGINT | 8 | — |  |
| createAzsDate | TIMESTAMP | 8 | — |  |
| modifyDate | BIGINT | 8 | — |  |
| synchronizationState | SMALLINT | 2 | — |  |
| synchronizationDate | TIMESTAMP | 8 | — |  |
| synchronizationType | SMALLINT | 2 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- dcItemsGrpsBD (5)
- dcItemsGrpsConstsCheck (5)
- dcItemsGrpsDataChangeLog (114)
- dcItemsGrpsGenHash (17)
- dcItemsGrpsGenID (1)
- dcItemsGrpsLockID (3)
- dcItemsGrpsParentIDCheck (17)
- dcItemsGrpsSysLock (27)

## dcLimitActionsTypes

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| LimitActionsTypeID | INTEGER | 4 | — | PRIMARY KEY PK_dcLimitActionsTypes |
| Name | VARCHAR | 200 | — |  |
| Hash | CHAR | 32 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- dcLimitActionsTypesGenHash (17)

## dcNds

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| NdsID | INTEGER | 4 | Да | PRIMARY KEY dcNds_PK |
| Name | VARCHAR | 200 | Да |  |
| Tax | NUMERIC(?, 2) | 8 | Да |  |
| Rem | VARCHAR | 2000 | — |  |
| Hash | CHAR | 32 | — |  |
| ExtCode | VARCHAR | 60 | — |  |
| synchronizationId | VARCHAR | 144 | — |  |
| createOfficeDate | BIGINT | 8 | — |  |
| createAzsDate | TIMESTAMP | 8 | — |  |
| modifyDate | BIGINT | 8 | — |  |
| synchronizationState | SMALLINT | 2 | — |  |
| synchronizationDate | TIMESTAMP | 8 | — |  |
| synchronizationType | SMALLINT | 2 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- dcNdsBU10 (3)
- dcNdsConstsCheck (5)
- dcNdsDataChangeLog (114)
- dcNdsGenHash (17)
- dcNdsGenID (1)
- dcNdsLockID (3)
- dcNdsSysLock (27)

## dcNp

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| NpID | INTEGER | 4 | Да | PRIMARY KEY dcNp_PK |
| Name | VARCHAR | 200 | Да |  |
| Tax | NUMERIC(?, 2) | 8 | Да |  |
| Rem | VARCHAR | 2000 | — |  |
| Hash | CHAR | 32 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- dcNpBU (3)
- dcNpConstsCheck (5)
- dcNpDataChangeLog (114)
- dcNpGenHash (17)
- dcNpGenID (1)
- dcNpLockID (3)
- dcNpSysLock (27)

## dcPartners

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| PartnerID | INTEGER | 4 | Да | PRIMARY KEY dcPartners_PK |
| PartnersGrpID | INTEGER | 4 | Да | → dcPartnersGrps.PartnersGrpID |
| Name | VARCHAR | 200 | Да |  |
| FullName | VARCHAR | 200 | Да |  |
| PriceID | INTEGER | 4 | Да | → dcPrices.PriceID |
| LegalAddress | VARCHAR | 400 | — |  |
| RealAddress | VARCHAR | 400 | — |  |
| Inn | VARCHAR | 48 | — |  |
| Rem | VARCHAR | 2000 | — |  |
| SaleDebt | NUMERIC(?, 2) | 8 | — |  |
| DiscoutValue | NUMERIC(?, 2) | 8 | — |  |
| DiscountType | INTEGER | 4 | — | → dcDiscountTypes.DiscountTypeID |
| Limit | NUMERIC(?, 2) | 8 | — |  |
| LimitPeriod | SMALLINT | 2 | Да |  |
| LimitAction | INTEGER | 4 | — | → dcLimitActionsTypes.LimitActionsTypeID |
| CachePeriod | SMALLINT | 2 | Да |  |
| DiscountThreshold | NUMERIC(?, 2) | 8 | — |  |
| Hash | CHAR | 32 | — |  |
| ExtCode | VARCHAR | 60 | — |  |
| BankName | VARCHAR | 200 | — |  |
| BankAddress | VARCHAR | 400 | — |  |
| Account | VARCHAR | 80 | — |  |
| LoroAccount | VARCHAR | 80 | — |  |
| OKPO | VARCHAR | 32 | — |  |
| BIC | VARCHAR | 36 | — |  |
| KPP | VARCHAR | 36 | — |  |
| synchronizationId | VARCHAR | 144 | — |  |
| modifyDate | BIGINT | 8 | — |  |
| synchronizationDate | TIMESTAMP | 8 | — |  |
| ExternalOwner | INTEGER | 4 | Да |  |
| ExternalID | INTEGER | 4 | Да |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- dcPartnersBU (3)
- dcPartnersConstsCheck (5)
- dcPartnersDataChangeLog (114)
- dcPartnersGenHash (17)
- dcPartnersGenID (1)
- dcPartnersLockID (3)
- dcPartnersSysLock (27)

## dcPartnersGrps

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| PartnersGrpID | INTEGER | 4 | Да | PRIMARY KEY dcPartnersGrps_PK |
| ParentID | INTEGER | 4 | Да |  |
| Name | VARCHAR | 200 | Да |  |
| Rem | VARCHAR | 2000 | — |  |
| Hash | CHAR | 32 | — |  |
| ExtCode | VARCHAR | 60 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- dcPartnersGrpsBD (5)
- dcPartnersGrpsBI (1)
- dcPartnersGrpsBU (3)
- dcPartnersGrpsConstsCheck (5)
- dcPartnersGrpsDataChangeLog (114)
- dcPartnersGrpsGenHash (17)
- dcPartnersGrpsGenID (1)
- dcPartnersGrpsLockID (3)
- dcPartnersGrpsSysLock (27)

## dcPaymentModes

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| PaymentModeID | INTEGER | 4 | Да | PRIMARY KEY dcPaymentModes_PK |
| Name | VARCHAR | 200 | Да |  |
| InstID | VARCHAR | 38 | — |  |
| PMID | VARCHAR | 38 | — |  |
| Config | BLOB | 8 | — |  |
| ExtCode | VARCHAR | 60 | — |  |
| Color | INTEGER | 4 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- dcPaymentModesGenID (1)
- dcPaymentModesLockID (3)
- dcPaymentModesSysLock (5)

## dcPrices

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| PriceID | INTEGER | 4 | Да | PRIMARY KEY dcPrices_PK |
| BasePriceID | INTEGER | 4 | Да |  |
| Name | VARCHAR | 200 | Да |  |
| ProcentValue | NUMERIC(?, 2) | 8 | Да |  |
| CurrencyValue | NUMERIC(?, 2) | 8 | Да |  |
| Rem | VARCHAR | 2000 | — |  |
| WithinNDS | INTEGER | 4 | Да | → dcBooleans.BooleanID |
| Hash | CHAR | 32 | — |  |
| ExtCode | VARCHAR | 60 | — |  |
| synchronizationId | VARCHAR | 144 | — |  |
| createOfficeDate | BIGINT | 8 | — |  |
| createAzsDate | TIMESTAMP | 8 | — |  |
| modifyDate | BIGINT | 8 | — |  |
| synchronizationState | SMALLINT | 2 | — |  |
| synchronizationDate | TIMESTAMP | 8 | — |  |
| synchronizationType | SMALLINT | 2 | — |  |
| RoundingType | INTEGER | 4 | Да |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- dcPricesAI (2)
- dcPricesAU (4)
- dcPricesBI (1)
- dcPricesBU (3)
- dcPricesBasePriceIDCheck (17)
- dcPricesConstsCheck (5)
- dcPricesDataChangeLog (114)
- dcPricesGenHash (17)
- dcPricesGenID (1)
- dcPricesLockID (3)
- dcPricesRefCheck (5)
- dcPricesSysLock (27)

## dcPumps

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| PumpID | INTEGER | 4 | Да | PRIMARY KEY dcPumps_PK |
| Num | SMALLINT | 2 | Да |  |
| Deleted | INTEGER | 4 | Да |  |
| DeviceGUID | VARCHAR | 38 | — |  |
| Address | SMALLINT | 2 | Да |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- dcPumpGenID (1)
- dcPumpLockID (3)
- dcPumpsSessionLockTr (1)
- dcPumpsTrUpdateHose (4)

## dcStorages

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| StorageID | INTEGER | 4 | Да | PRIMARY KEY dcStorages_PK |
| FirmID | INTEGER | 4 | Да | → dcFirms.FirmID |
| Name | VARCHAR | 200 | Да |  |
| FullName | VARCHAR | 200 | Да |  |
| Rem | VARCHAR | 2000 | — |  |
| Hash | CHAR | 32 | — |  |
| ExtCode | VARCHAR | 60 | — |  |
| synchronizationId | VARCHAR | 144 | — |  |
| modifyDate | BIGINT | 8 | — |  |
| synchronizationDate | TIMESTAMP | 8 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- dcStoragesBU (3)
- dcStoragesConstsCheck (5)
- dcStoragesDataChangeLog (114)
- dcStoragesGenHash (17)
- dcStoragesGenID (1)
- dcStoragesLockID (3)
- dcStoragesSysLock (27)

## dcTanks

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| TankID | INTEGER | 4 | Да | PRIMARY KEY dcTanks_PK |
| Num | SMALLINT | 2 | Да |  |
| FuelID | INTEGER | 4 | Да | → dcFuels.FuelID |
| MaxVolume | NUMERIC(?, 2) | 8 | Да |  |
| MaxHeight | INTEGER | 4 | Да |  |
| IsCalibTable | INTEGER | 4 | Да |  |
| DeadRest | INTEGER | 4 | Да |  |
| CalculVolume | NUMERIC(?, 2) | 8 | Да |  |
| Address | SMALLINT | 2 | Да |  |
| DeadRestLiter | NUMERIC(?, 2) | 8 | Да |  |
| WaterAlarm | INTEGER | 4 | Да |  |
| GaugeAddress | SMALLINT | 2 | Да |  |
| Deleted | INTEGER | 4 | Да |  |
| LevelGauge | VARCHAR | 38 | Да |  |
| ExtCode | VARCHAR | 60 | — |  |
| IsNonDimensional | INTEGER | 4 | Да |  |
| CalculMass | NUMERIC(?, 2) | 8 | Да |  |
| Name | VARCHAR | 28 | — |  |
| IsAccessible | INTEGER | 4 | Да |  |
| PAZPressureInWalls | VARCHAR | 38 | — |  |
| PAZPressureInWallsAddress | SMALLINT | 2 | — |  |
| PAZGasContent | VARCHAR | 38 | — |  |
| PAZGasContentAddress | SMALLINT | 2 | — |  |
| IsVisibleInPanel | INTEGER | 4 | Да |  |
| OldTankId | INTEGER | 4 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- dcTankLockID (3)
- dcTanksCheckRef (3)
- dcTanksGenID (1)
- dcTanksSessionLockTr (1)
- dcTanksSetName (1)
- dcTanksUpdateTr (3)
- dcTanks_AI0 (2)

## dcUnits

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| UnitID | INTEGER | 4 | Да | PRIMARY KEY dcUnits_PK |
| Name | VARCHAR | 200 | Да |  |
| FullName | VARCHAR | 200 | Да |  |
| Rem | VARCHAR | 2000 | — |  |
| Hash | CHAR | 32 | — |  |
| ExtCode | VARCHAR | 60 | — |  |
| synchronizationId | VARCHAR | 144 | — |  |
| createOfficeDate | BIGINT | 8 | — |  |
| createAzsDate | TIMESTAMP | 8 | — |  |
| modifyDate | BIGINT | 8 | — |  |
| synchronizationState | SMALLINT | 2 | — |  |
| synchronizationDate | TIMESTAMP | 8 | — |  |
| synchronizationType | SMALLINT | 2 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- dcUnitsBU (3)
- dcUnitsConstsCheck (5)
- dcUnitsDataChangeLog (114)
- dcUnitsGenHash (17)
- dcUnitsGenID (1)
- dcUnitsLockID (3)
- dcUnitsSysLock (27)

## dcWOOrders

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| WOOrdersID | INTEGER | 4 | Да | PRIMARY KEY PK_dcWOOrders |
| ExternalID | VARCHAR | 400 | — |  |
| Pump | INTEGER | 4 | — |  |
| FuelExtCode | VARCHAR | 60 | — |  |
| OrderType | INTEGER | 4 | — |  |
| Quantity | BIGINT | 8 | — |  |
| Price | BIGINT | 8 | — |  |
| Amount | BIGINT | 8 | — |  |
| Card | VARCHAR | 200 | — |  |
| Rrn | VARCHAR | 200 | — |  |
| BillImage | VARCHAR | 1020 | — |  |
| RealQuantity | BIGINT | 8 | — |  |
| RealAmount | BIGINT | 8 | — |  |
| Reason | VARCHAR | 1020 | — |  |
| AzsOrderID | BIGINT | 8 | — |  |
| Status | VARCHAR | 200 | — |  |
| OfficeCreateDate | BIGINT | 8 | — |  |
| ExternalSysytem | VARCHAR | 200 | — |  |
| SendToWO | INTEGER | 4 | — |  |
| UID | VARCHAR | 38 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- dcWOOrders_BI0 (1)

## flDecrees

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| DecreeID | INTEGER | 4 | Да | PRIMARY KEY INTEG_579 |
| DuctTypeID | INTEGER | 4 | — | → sysDuctTypes.DuctTypeID |
| DocCode | VARCHAR | 160 | Да |  |
| DocLineCode | VARCHAR | 160 | Да |  |
| DocNo | VARCHAR | 160 | Да |  |
| DocLineNo | SMALLINT | 2 | Да |  |
| DocDateTime | TIMESTAMP | 8 | Да |  |
| FuelName | VARCHAR | 400 | — |  |
| FuelCode | VARCHAR | 320 | Да |  |
| TankName | VARCHAR | 28 | — |  |
| TankCode | VARCHAR | 320 | Да |  |
| OrderValue | NUMERIC(?, 2) | 8 | Да |  |
| DuctSpecialityCode | VARCHAR | 160 | Да |  |
| CarNumber | VARCHAR | 200 | Да |  |
| AgentName | VARCHAR | 400 | Да |  |
| PasscardCode | VARCHAR | 400 | Да |  |
| SectionNo | SMALLINT | 2 | Да |  |
| SectionVolume | NUMERIC(?, 2) | 8 | Да |  |
| AccountingType | INTEGER | 4 | Да |  |
| IncomingDecreeData | BLOB | 8 | — |  |
| DecreeState | INTEGER | 4 | Да |  |
| ExecVolume | NUMERIC(?, 2) | 8 | Да |  |
| ExecMass | NUMERIC(?, 2) | 8 | Да |  |
| Temperature | NUMERIC(?, 1) | 8 | — |  |
| Density | NUMERIC(?, 4) | 8 | Да |  |
| OrderType | INTEGER | 4 | — |  |
| ExtData | BLOB | 8 | — |  |
| DecreeSource | VARCHAR | 160 | — |  |
| OrderMass | NUMERIC(?, 2) | 8 | — |  |
| OperatorName | VARCHAR | 200 | — |  |
| MeasurementMethod | SMALLINT | 2 | — |  |
| DuctState | SMALLINT | 2 | — |  |
| SignOfProd | SMALLINT | 2 | — |  |
| AdditivesName | VARCHAR | 400 | — |  |
| AdditivesVolume | NUMERIC(?, 2) | 8 | — |  |
| ErrorMessage | VARCHAR | 2000 | — |  |
| AdderDuctValueBefore | NUMERIC(?, 2) | 8 | — |  |
| AdderDuctValueAfter | NUMERIC(?, 2) | 8 | — |  |
| AdderAdditivesValueBefore | NUMERIC(?, 2) | 8 | — |  |
| AdderAdditivesValueAfter | NUMERIC(?, 2) | 8 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- flDecreeIDTr (1)

## flDosePass

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| DosePassID | INTEGER | 4 | Да | PRIMARY KEY INTEG_538 |
| TankID | INTEGER | 4 | Да | → dcTanks.TankID |
| BeginInstant | TIMESTAMP | 8 | Да |  |
| FinishInstant | TIMESTAMP | 8 | Да |  |
| Dose | NUMERIC(?, 2) | 8 | Да |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- flTrDosePassGenID (1)

## flGasOrders

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| GasOrderID | INTEGER | 4 | Да | PRIMARY KEY flGasOrdersPK |
| GasPostID | INTEGER | 4 | Да | → dcGasPosts.GasPostID |
| SessionID | INTEGER | 4 | — | → sysSessions.SessionID |
| OrderNum | INTEGER | 4 | Да |  |
| Volume | NUMERIC(?, 2) | 8 | Да |  |
| Amount | NUMERIC(?, 2) | 8 | Да |  |
| DateTime | TIMESTAMP | 8 | Да |  |
| PaymentModeID | INTEGER | 4 | — | → dcPaymentModes.PaymentModeID |
| InitialPressure | INTEGER | 4 | Да |  |
| Temperature | NUMERIC(?, 1) | 8 | Да |  |
| ClientName | VARCHAR | 200 | — |  |
| ClientOPF | VARCHAR | 40 | Да |  |
| ClientCode | INTEGER | 4 | Да |  |
| CardCode | VARCHAR | 160 | Да |  |
| CarModel | VARCHAR | 200 | Да |  |
| CarRegNumber | VARCHAR | 160 | Да |  |
| GBOCapacity | INTEGER | 4 | Да |  |
| IsCash | INTEGER | 4 | Да |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- flGasOrdersBI (1)
- flGasOrdersCashesTr (114)
- flGasOrdersIDTr (1)
- flGasOrdersSessionCheckTr (1)

## flInDuctOrders

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| InDuctOrderID | INTEGER | 4 | Да | PRIMARY KEY INTEG_539 |
| OrderNum | INTEGER | 4 | Да | UNIQUE flInDuctOrders_Num_Ses_UNQ |
| SessionID | INTEGER | 4 | — | UNIQUE flInDuctOrders_Num_Ses_UNQ, → sysSessions.SessionID |
| DuctID | INTEGER | 4 | Да | → dcDucts.DuctID |
| FuelID | INTEGER | 4 | Да | → dcFuels.FuelID |
| TankID | INTEGER | 4 | Да | → dcTanks.TankID |
| DateTime | TIMESTAMP | 8 | Да |  |
| Volume | NUMERIC(?, 2) | 8 | Да |  |
| Temperature | NUMERIC(?, 1) | 8 | — |  |
| Mass | NUMERIC(?, 2) | 8 | Да |  |
| AccountingType | INTEGER | 4 | Да |  |
| ExData | BLOB | 8 | Да |  |
| PaymentModeID | INTEGER | 4 | Да | → dcPaymentModes.PaymentModeID |
| Amount | NUMERIC(?, 2) | 8 | Да |  |
| Remark | VARCHAR | 40 | Да |  |
| Density | NUMERIC(?, 4) | 8 | Да |  |
| HeadID | INTEGER | 4 | Да |  |
| AdditiveFormulaID | INTEGER | 4 | — | → dcAdditiveFormulas.AdditiveFormulaID |
| DecreeID | INTEGER | 4 | — | → flDecrees.DecreeID |
| PartnerID | INTEGER | 4 | — |  |
| AgentID | INTEGER | 4 | — |  |
| MeasuringsData | BLOB | 8 | — |  |
| ExtUserData | BLOB | 8 | — |  |
| MassNetto | NUMERIC(?, 2) | 8 | Да |  |
| UID | VARCHAR | 38 | — |  |
| BaseFuelVolume | NUMERIC(?, 2) | 8 | — |  |
| BaseFuelMass | NUMERIC(?, 2) | 8 | — |  |
| AdditiveVolume | NUMERIC(?, 2) | 8 | — |  |
| AdditiveMass | NUMERIC(?, 2) | 8 | — |  |
| Factor_K | NUMERIC(?, 2) | 8 | — |  |
| OrderSource | INTEGER | 4 | Да |  |
| OperationType | INTEGER | 4 | Да |  |
| StatusOrder | INTEGER | 4 | Да |  |
| DriverID | INTEGER | 4 | Да | → dcDrivers.DriverID |
| FuelTransferTankID | INTEGER | 4 | Да |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- flInDuctOrdersBI (1)
- flInDuctOrdersFuelRegTr (18)
- flInDuctOrdersGenID (1)
- flInDuctOrdersLockID (3)
- flInDuctOrdersSessionIDCheck (1)
- flInDuctOrders_UpdateSesTanks (114)
- flInDuctOrders_UpdateTanks (114)

## flInDuctOrdersExtInfo

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| InDuctInfoID | INTEGER | 4 | Да | PRIMARY KEY INTEG_706 |
| InDuctOrderID | INTEGER | 4 | Да | → flInDuctOrders.InDuctOrderID |
| DensityInStart | NUMERIC(?, 4) | 8 | — |  |
| DensityInEnd | NUMERIC(?, 4) | 8 | — |  |
| TemperatureInStart | NUMERIC(?, 1) | 8 | — |  |
| TemperatureInEnd | NUMERIC(?, 1) | 8 | — |  |
| AdderVolumeInStart | NUMERIC(?, 2) | 8 | — |  |
| AdderVolumeInEnd | NUMERIC(?, 2) | 8 | — |  |
| AdderMassInStart | NUMERIC(?, 2) | 8 | — |  |
| AdderMassInEnd | NUMERIC(?, 2) | 8 | — |  |
| DateTimeStart | TIMESTAMP | 8 | — |  |
| DateTimeEnd | TIMESTAMP | 8 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- flInDuctOrdersExtInfoGenIDTrg (1)

## flInDuctSensorReadings

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| ReadingsID | INTEGER | 4 | — | PRIMARY KEY PK_flInDuctSensorReadings |
| ReadingsTime | TIMESTAMP | 8 | Да |  |
| SessionID | INTEGER | 4 | Да | → sysSessions.SessionID |
| DuctID | INTEGER | 4 | — | → dcDucts.DuctID |
| OrderID | INTEGER | 4 | Да | → flInDuctOrders.InDuctOrderID |
| Volume | NUMERIC(?, 2) | 8 | — |  |
| Mass | NUMERIC(?, 2) | 8 | — |  |
| Amount | NUMERIC(?, 2) | 8 | — |  |
| Density | NUMERIC(?, 4) | 8 | — |  |
| AverageDensity | NUMERIC(?, 4) | 8 | — |  |
| Temperature | NUMERIC(?, 1) | 8 | — |  |
| AverageTemperature | NUMERIC(?, 1) | 8 | — |  |
| Productivity | NUMERIC(?, 4) | 8 | — |  |
| AverageProductivity | NUMERIC(?, 4) | 8 | — |  |
| PressureIn | NUMERIC(?, 4) | 8 | — |  |
| PressureMass | NUMERIC(?, 4) | 8 | — |  |
| PressureOut | NUMERIC(?, 4) | 8 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- flInDuctSensorReadings_BI0 (1)

## flLockHoses

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| LockHoseID | INTEGER | 4 | Да | PRIMARY KEY PK_flLockHoses |
| Num | SMALLINT | 2 | Да |  |
| WorkbenchID | INTEGER | 4 | — | → sysWorkbenchs.WorkbenchID |
| UserID | INTEGER | 4 | — | → sysUsers.UserID |
| DateTime | TIMESTAMP | 8 | Да |  |
| HoseID | INTEGER | 4 | — | → dcHoses.HoseID |
| Action | SMALLINT | 2 | Да |  |
| Description | VARCHAR | 4004 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- flLockHosesPostEvent (26)
- flLockHoses_BI (1)

## flLossRetirement

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| LossRetID | INTEGER | 4 | Да | PRIMARY KEY PK_flLossRetirement |
| SessionID | INTEGER | 4 | Да | → sysSessions.SessionID |
| TankID | INTEGER | 4 | Да | → dcTanks.TankID |
| FuelID | INTEGER | 4 | Да | → dcFuels.FuelID |
| Instant | TIMESTAMP | 8 | Да |  |
| Volume | NUMERIC(?, 2) | 8 | Да |  |
| Mass | NUMERIC(?, 2) | 8 | Да |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- flLossRetirementFuelRegTr (114)
- flLossRetirementGenIDTr (1)
- flLossRetirementLockIDTr (3)
- flLossRetirementSesTanksTr (114)
- flLossRetirementTanksTr (114)

## flOrders

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| OrderID | INTEGER | 4 | Да | PRIMARY KEY flOrders |
| SessionID | INTEGER | 4 | Да | → sysSessions.SessionID, UNIQUE flOrders_SessionID_OrderNum_UNQ |
| OrderNum | INTEGER | 4 | Да | UNIQUE flOrders_SessionID_OrderNum_UNQ |
| Volume | NUMERIC(?, 2) | 8 | Да |  |
| Amount | NUMERIC(?, 2) | 8 | Да |  |
| DateTime | TIMESTAMP | 8 | Да |  |
| TankID | INTEGER | 4 | Да | → dcTanks.TankID |
| FuelID | INTEGER | 4 | Да | → dcFuels.FuelID |
| HoseID | INTEGER | 4 | Да | → dcHoses.HoseID |
| PaymentModeID | INTEGER | 4 | Да | → dcPaymentModes.PaymentModeID |
| Remark | VARCHAR | 40 | Да |  |
| Density | NUMERIC(?, 4) | 8 | Да |  |
| Temperature | NUMERIC(?, 1) | 8 | — |  |
| Mass | NUMERIC(?, 2) | 8 | Да |  |
| ExtData | BLOB | 8 | — |  |
| UID | VARCHAR | 38 | — |  |
| LocalSessionID | INTEGER | 4 | Да | → sysLocalSessions.LocalSessionID |
| Price | NUMERIC(?, 2) | 8 | — |  |
| PricePump | NUMERIC(?, 2) | 8 | — |  |
| MeasuringsData | BLOB | 8 | — |  |
| ExtUserData | BLOB | 8 | — |  |
| VolumeOrdered | NUMERIC(?, 2) | 8 | Да |  |
| StatusOrder | INTEGER | 4 | Да |  |
| OrderSource | INTEGER | 4 | Да |  |
| CardType | INTEGER | 4 | Да |  |
| CardCode | VARCHAR | 160 | Да |  |
| AmountCashless | NUMERIC(?, 2) | 8 | Да |  |
| AmountCash | NUMERIC(?, 2) | 8 | Да |  |
| AmountDiscount | NUMERIC(?, 2) | 8 | Да |  |
| DriverID | INTEGER | 4 | Да | → dcDrivers.DriverID |
| AgentID | INTEGER | 4 | Да | → dcAgents.AgentID |
| AmountBonuses | NUMERIC(?, 2) | 8 | Да |  |
| FiscalNumber | INTEGER | 4 | Да |  |
| FNRegNumber | VARCHAR | 38 | Да |  |
| AccruedBonuses | NUMERIC(?, 2) | 8 | Да |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- dcOrdersLockID (3)
- flOrdersBI (1)
- flOrdersCheckOrderData (3)
- flOrdersGenID (1)
- flOrdersPostEventTr (114)
- flOrdersSessionIDCheck (1)
- flOrdersTrFuelReg (114)
- flOrders_UpdateSesTanks (114)
- flOrders_UpdateTanks (114)

## flOrdersExtInfo

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| PumpInfoID | INTEGER | 4 | Да | PRIMARY KEY INTEG_692 |
| OrderID | INTEGER | 4 | Да | → flOrders.OrderID |
| DensityInStart | NUMERIC(?, 4) | 8 | — |  |
| DensityInEnd | NUMERIC(?, 4) | 8 | — |  |
| TemperatureInStart | NUMERIC(?, 1) | 8 | — |  |
| TemperatureInEnd | NUMERIC(?, 1) | 8 | — |  |
| AdderVolumeInStart | NUMERIC(?, 2) | 8 | — |  |
| AdderVolumeInEnd | NUMERIC(?, 2) | 8 | — |  |
| AdderMassInStart | NUMERIC(?, 2) | 8 | — |  |
| AdderMassInEnd | NUMERIC(?, 2) | 8 | — |  |
| DateTimeStart | TIMESTAMP | 8 | — |  |
| DateTimeEnd | TIMESTAMP | 8 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- flOrdersGenPumpInfoIDTrigger (1)

## flOutDuctOrders

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| OutDuctOrderID | INTEGER | 4 | Да | PRIMARY KEY INTEG_540 |
| OrderNum | INTEGER | 4 | Да | UNIQUE flOutDuctOrders_Num_Ses_UNQ |
| SessionID | INTEGER | 4 | — | UNIQUE flOutDuctOrders_Num_Ses_UNQ, → sysSessions.SessionID |
| DuctID | INTEGER | 4 | Да | → dcDucts.DuctID |
| FuelID | INTEGER | 4 | Да | → dcFuels.FuelID |
| TankID | INTEGER | 4 | Да | → dcTanks.TankID |
| DateTime | TIMESTAMP | 8 | Да |  |
| Volume | NUMERIC(?, 2) | 8 | Да |  |
| Temperature | NUMERIC(?, 1) | 8 | — |  |
| Mass | NUMERIC(?, 2) | 8 | — |  |
| AccountingType | INTEGER | 4 | Да |  |
| ExData | BLOB | 8 | Да |  |
| PaymentModeID | INTEGER | 4 | Да | → dcPaymentModes.PaymentModeID |
| Amount | NUMERIC(?, 2) | 8 | Да |  |
| Remark | VARCHAR | 40 | Да |  |
| Density | NUMERIC(?, 4) | 8 | Да |  |
| HeadID | INTEGER | 4 | Да |  |
| AdditiveFormulaID | INTEGER | 4 | — | → dcAdditiveFormulas.AdditiveFormulaID |
| DecreeID | INTEGER | 4 | — | → flDecrees.DecreeID |
| PartnerID | INTEGER | 4 | — |  |
| AgentID | INTEGER | 4 | — |  |
| MeasuringsData | BLOB | 8 | — |  |
| ExtUserData | BLOB | 8 | — |  |
| MassNetto | NUMERIC(?, 2) | 8 | Да |  |
| UID | VARCHAR | 38 | — |  |
| BaseFuelVolume | NUMERIC(?, 2) | 8 | — |  |
| BaseFuelMass | NUMERIC(?, 2) | 8 | — |  |
| AdditiveVolume | NUMERIC(?, 2) | 8 | — |  |
| AdditiveMass | NUMERIC(?, 2) | 8 | — |  |
| Factor_K | NUMERIC(?, 2) | 8 | — |  |
| OrderSource | INTEGER | 4 | Да |  |
| OperationType | INTEGER | 4 | Да |  |
| StatusOrder | INTEGER | 4 | Да |  |
| DriverID | INTEGER | 4 | Да | → dcDrivers.DriverID |
| FuelTransferTankID | INTEGER | 4 | Да |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- flOutDuctOrdersBI (1)
- flOutDuctOrdersFuelRegTr (18)
- flOutDuctOrdersGenID (1)
- flOutDuctOrdersLockID (3)
- flOutDuctOrdersSessionIDCheck (1)
- flOutDuctOrders_UpdateSesTanks (114)
- flOutDuctOrders_UpdateTanks (114)

## flOutDuctOrdersExtInfo

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| OutDuctInfoID | INTEGER | 4 | Да | PRIMARY KEY INTEG_713 |
| OutDuctOrderID | INTEGER | 4 | Да | → flOutDuctOrders.OutDuctOrderID |
| DensityInStart | NUMERIC(?, 4) | 8 | — |  |
| DensityInEnd | NUMERIC(?, 4) | 8 | — |  |
| TemperatureInStart | NUMERIC(?, 1) | 8 | — |  |
| TemperatureInEnd | NUMERIC(?, 1) | 8 | — |  |
| AdderVolumeInStart | NUMERIC(?, 2) | 8 | — |  |
| AdderVolumeInEnd | NUMERIC(?, 2) | 8 | — |  |
| AdderMassInStart | NUMERIC(?, 2) | 8 | — |  |
| AdderMassInEnd | NUMERIC(?, 2) | 8 | — |  |
| DateTimeStart | TIMESTAMP | 8 | — |  |
| DateTimeEnd | TIMESTAMP | 8 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- flOutDuctOrdersExtInfoGenIDTrg (1)

## flOutDuctSensorReadings

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| ReadingsID | INTEGER | 4 | — | PRIMARY KEY PK_flOutDuctSensorReadings |
| ReadingsTime | TIMESTAMP | 8 | Да |  |
| SessionID | INTEGER | 4 | Да | → sysSessions.SessionID |
| DuctID | INTEGER | 4 | — | → dcDucts.DuctID |
| OrderID | INTEGER | 4 | Да | → flOutDuctOrders.OutDuctOrderID |
| Volume | NUMERIC(?, 2) | 8 | — |  |
| Mass | NUMERIC(?, 2) | 8 | — |  |
| Amount | NUMERIC(?, 2) | 8 | — |  |
| Density | NUMERIC(?, 4) | 8 | — |  |
| AverageDensity | NUMERIC(?, 4) | 8 | — |  |
| Temperature | NUMERIC(?, 1) | 8 | — |  |
| AverageTemperature | NUMERIC(?, 1) | 8 | — |  |
| Productivity | NUMERIC(?, 4) | 8 | — |  |
| AverageProductivity | NUMERIC(?, 4) | 8 | — |  |
| PressureIn | NUMERIC(?, 4) | 8 | — |  |
| PressureMass | NUMERIC(?, 4) | 8 | — |  |
| PressureOut | NUMERIC(?, 4) | 8 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- flOutDuctSensorReadings_BI0 (1)

## flRecepts

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| ReceptID | INTEGER | 4 | Да | PRIMARY KEY flRecepts_PK |
| SessionID | INTEGER | 4 | Да | → sysSessions.SessionID |
| ReceptDateTime | TIMESTAMP | 8 | Да |  |
| DocVolume | NUMERIC(?, 2) | 8 | Да |  |
| Discrepancy | NUMERIC(?, 2) | 8 | Да |  |
| PartnerID | INTEGER | 4 | Да | → dcPartners.PartnerID |
| DocNumber | VARCHAR | 40 | — |  |
| DocCarNumber | VARCHAR | 40 | — |  |
| DocMass | NUMERIC(?, 2) | 8 | — |  |
| DocDensity | NUMERIC(?, 4) | 8 | — |  |
| DocTemperature | NUMERIC(?, 1) | 8 | — |  |
| TankID | INTEGER | 4 | Да | → dcTanks.TankID |
| FuelID | INTEGER | 4 | Да | → dcFuels.FuelID |
| DocFuelPrice | NUMERIC(?, 2) | 8 | Да |  |
| ReceptNumber | INTEGER | 4 | Да |  |
| LocalSessionID | INTEGER | 4 | Да | → sysLocalSessions.LocalSessionID |
| MeasuringsData | BLOB | 8 | — |  |
| ExtUserData | BLOB | 8 | — |  |
| UID | VARCHAR | 38 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- dcResceptsLockID (3)
- flReceptsGenID (1)
- flReceptsGenNum (1)
- flReceptsTrFuelReg (114)
- flRecepts_UpdateSesTanks (114)
- flRecepts_UpdateTanks (114)

## flSesDucts

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| SesDuctID | INTEGER | 4 | — | PRIMARY KEY INTEG_541 |
| SessionID | INTEGER | 4 | Да | UNIQUE flSesDucts_SessionID_DuctID_UNQ, → sysSessions.SessionID |
| DuctID | INTEGER | 4 | Да | → dcDucts.DuctID, UNIQUE flSesDucts_SessionID_DuctID_UNQ |
| StartAdder | NUMERIC(?, 2) | 8 | — |  |
| EndAdder | NUMERIC(?, 2) | 8 | — |  |
| AdderSize | INTEGER | 4 | Да |  |
| StartMassAdder | NUMERIC(?, 2) | 8 | — |  |
| EndMassAdder | NUMERIC(?, 2) | 8 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- flSesDuctsGenID (1)
- flSesDuctsLockID (3)

## flSesHoses

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| SessionID | INTEGER | 4 | Да | PRIMARY KEY flSesHoses, → sysSessions.SessionID |
| HoseID | INTEGER | 4 | Да | PRIMARY KEY flSesHoses |
| ThroughNumber | SMALLINT | 2 | Да |  |
| StartAdder | NUMERIC(?, 2) | 8 | — |  |
| EndAdder | NUMERIC(?, 2) | 8 | — |  |
| TankNum | SMALLINT | 2 | Да |  |
| FuelName | VARCHAR | 52 | Да |  |
| PumpNum | SMALLINT | 2 | Да |  |
| NumInPump | SMALLINT | 2 | Да |  |
| AdderSize | INTEGER | 4 | Да |  |

## flSesTanks

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| SessionID | INTEGER | 4 | Да | PRIMARY KEY flSesTanks_PK, → sysSessions.SessionID |
| TankID | INTEGER | 4 | Да | PRIMARY KEY flSesTanks_PK |
| FuelName | VARCHAR | 52 | Да |  |
| TankNum | SMALLINT | 2 | Да |  |
| Price | NUMERIC(?, 2) | 8 | Да |  |
| StartFuelVolume | NUMERIC(?, 2) | 8 | Да |  |
| ReceptVolume | NUMERIC(?, 2) | 8 | Да |  |
| PumpVolume | NUMERIC(?, 2) | 8 | Да |  |
| FactFuelVolume | NUMERIC(?, 2) | 8 | — |  |
| Density | NUMERIC(?, 4) | 8 | — |  |
| Temperature | NUMERIC(?, 1) | 8 | — |  |
| Height | INTEGER | 4 | — |  |
| Mass | NUMERIC(?, 2) | 8 | — |  |
| Water | INTEGER | 4 | — |  |
| InDuctVolume | NUMERIC(?, 2) | 8 | Да |  |
| OutDuctVolume | NUMERIC(?, 2) | 8 | Да |  |
| LossVolume | NUMERIC(?, 2) | 8 | Да |  |
| SurplusVolume | NUMERIC(?, 2) | 8 | Да |  |
| InDuctMass | NUMERIC(?, 2) | 8 | Да |  |
| OutDuctMass | NUMERIC(?, 2) | 8 | Да |  |
| PumpMass | NUMERIC(?, 2) | 8 | Да |  |
| ReceptMass | NUMERIC(?, 2) | 8 | Да |  |
| LossMass | NUMERIC(?, 2) | 8 | Да |  |
| SurplusMass | NUMERIC(?, 2) | 8 | Да |  |
| StartMass | NUMERIC(?, 2) | 8 | Да |  |
| DominantAccountingType | INTEGER | 4 | — |  |
| IsAccessible | INTEGER | 4 | Да |  |
| TankName | VARCHAR | 28 | — |  |
| DensityInStart | NUMERIC(?, 4) | 8 | Да |  |
| TemperatureInStart | NUMERIC(?, 1) | 8 | Да |  |

## flSurplusPosting

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| SurplusPostingID | INTEGER | 4 | Да | PRIMARY KEY PK_flSurplusPosting |
| SessionID | INTEGER | 4 | Да | → sysSessions.SessionID |
| TankID | INTEGER | 4 | Да | → dcTanks.TankID |
| FuelID | INTEGER | 4 | Да | → dcFuels.FuelID |
| Instant | TIMESTAMP | 8 | Да |  |
| Volume | NUMERIC(?, 2) | 8 | Да |  |
| Mass | NUMERIC(?, 2) | 8 | Да |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- flSurplusPostinSesTanksTr (114)
- flSurplusPostingFuelRegTr (114)
- flSurplusPostingGenIDTr (1)
- flSurplusPostingLockIDTr (3)
- flSurplusPostingTanksTr (114)

## flTankLevelEvents

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| TankLevelEventID | INTEGER | 4 | Да | PRIMARY KEY INTEG_542 |
| TankID | INTEGER | 4 | Да | → dcTanks.TankID |
| Instant | TIMESTAMP | 8 | Да |  |
| Level | INTEGER | 4 | Да |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- flTrGenTankLevelEventID (1)

## flTechReturns

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| TechReturnID | INTEGER | 4 | Да | PRIMARY KEY INTEG_543 |
| Code | INTEGER | 4 | Да |  |
| Instant | TIMESTAMP | 8 | Да |  |
| SessionID | INTEGER | 4 | Да | → sysSessions.SessionID |
| FuelID | INTEGER | 4 | Да | → dcFuels.FuelID |
| TankID | INTEGER | 4 | Да | → dcTanks.TankID |
| Volume | NUMERIC(?, 2) | 8 | Да |  |
| Mass | NUMERIC(?, 2) | 8 | Да |  |
| Density | NUMERIC(?, 4) | 8 | Да |  |
| LocalSessionID | INTEGER | 4 | Да | → sysLocalSessions.LocalSessionID |

Триггеры и их коды RDB$TRIGGER_TYPE

- flTechReturnsTrLockID (3)
- flTechReturns_UpdateSesTanks (114)
- flTechReturns_UpdateTanks (114)
- flTrTechReturnsCode (1)
- flTrTechReturnsFuelReg (114)
- flTrTechReturnsGenID (1)

## ipNPOrders

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| NPOrderID | INTEGER | 4 | Да | PRIMARY KEY PK_ipNPOrders |
| DocTypeID | INTEGER | 4 | — | → sysDocTypes.DocTypeID |
| Date | TIMESTAMP | 8 | Да |  |
| CardCode | VARCHAR | 160 | Да |  |
| Volume | NUMERIC(?, 2) | 8 | — |  |
| Amount | NUMERIC(?, 2) | 8 | — |  |
| Price | NUMERIC(?, 2) | 8 | — |  |
| FuelID | INTEGER | 4 | — | → dcFuels.FuelID |

Триггеры и их коды RDB$TRIGGER_TYPE

- ipNPOrders_BI (1)

## ipRemitPackets

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| RemitPacketID | INTEGER | 4 | Да | PRIMARY KEY PK_ipRemitPackets |
| Date | TIMESTAMP | 8 | Да |  |
| Priority | SMALLINT | 2 | Да |  |
| Packet | BLOB | 8 | Да |  |
| SendDate | TIMESTAMP | 8 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- ipRemitPacketsGenID (1)

## mtVerificationD

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| VerificationDID | INTEGER | 4 | Да | PRIMARY KEY mtVerificationD_PK |
| VerificationHID | INTEGER | 4 | Да | → mtVerificationH.VerificationHID |
| DuctType | INTEGER | 4 | Да |  |
| OrderId | INTEGER | 4 | Да |  |
| Volume | NUMERIC(?, 2) | 8 | Да |  |
| Mass | NUMERIC(?, 2) | 8 | Да |  |
| Density | NUMERIC(?, 4) | 8 | Да |  |
| Temperature | NUMERIC(?, 1) | 8 | — |  |
| VerificationData | BLOB | 8 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- mtGenVerDID (1)

## mtVerificationH

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| VerificationHID | INTEGER | 4 | Да | PRIMARY KEY mtVerificationH_PK |
| ProtNum | VARCHAR | 200 | — |  |
| ProtDate | TIMESTAMP | 8 | Да |  |
| DeviceNum | VARCHAR | 400 | — |  |
| EtalonDevice | VARCHAR | 2000 | — |  |
| VerificationPlace | VARCHAR | 400 | — |  |
| VerificationData | BLOB | 8 | — |  |
| LastUpdateData | TIMESTAMP | 8 | Да |  |
| Rem | VARCHAR | 2000 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- mtGenVerHID (1)

## rgCardRests

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| CardRestID | INTEGER | 4 | Да | PRIMARY KEY PK_rgCardRests |
| DocTypeID | INTEGER | 4 | — | → sysDocTypes.DocTypeID |
| DocID | INTEGER | 4 | — |  |
| SessionID | INTEGER | 4 | Да | → sysSessions.SessionID |
| DateTime | TIMESTAMP | 8 | Да |  |
| CardCode | VARCHAR | 160 | Да |  |
| PurseNum | INTEGER | 4 | Да |  |
| FuelName | VARCHAR | 52 | Да |  |
| PaymentModeID | INTEGER | 4 | — | → dcPaymentModes.PaymentModeID |
| Volume | NUMERIC(?, 2) | 8 | Да |  |
| Amount | NUMERIC(?, 2) | 8 | — |  |
| Price | NUMERIC(?, 2) | 8 | — |  |
| RestDelta | NUMERIC(?, 2) | 8 | Да |  |
| RestAfter | NUMERIC(?, 2) | 8 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- rgCardRests_BI (1)

## rgCashes

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| RgCashID | INTEGER | 4 | Да | PRIMARY KEY rgCashes_PK |
| Date | TIMESTAMP | 8 | Да |  |
| DocTypeID | INTEGER | 4 | Да | → sysDocTypes.DocTypeID |
| DocID | INTEGER | 4 | Да |  |
| DocPositionID | INTEGER | 4 | Да |  |
| CashID | INTEGER | 4 | Да | → dcCashes.CashID |
| Amount | NUMERIC(?, 2) | 8 | Да |  |
| SessionID | INTEGER | 4 | Да | → sysSessions.SessionID |

Триггеры и их коды RDB$TRIGGER_TYPE

- rgCashesFieldLockTr (3)
- rgCashesGenID (1)

## rgCoupons

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| CouponID | INTEGER | 4 | — | PRIMARY KEY PK_rgCoupons |
| Date | TIMESTAMP | 8 | Да |  |
| SessionID | INTEGER | 4 | — | → sysSessions.SessionID |
| DocTypeID | INTEGER | 4 | — | → sysDocTypes.DocTypeID |
| DocID | INTEGER | 4 | — |  |
| Volume | NUMERIC(?, 2) | 8 | Да |  |
| Amount | NUMERIC(?, 2) | 8 | — |  |
| CouponCode | VARCHAR | 400 | — |  |
| CouponFuelCode | VARCHAR | 400 | — |  |
| CouponFuelName | VARCHAR | 52 | Да |  |
| CouponNomCode | VARCHAR | 400 | — |  |
| CouponVolume | NUMERIC(?, 2) | 8 | Да |  |
| CouponExpDate | TIMESTAMP | 8 | — |  |
| VolumeFact | NUMERIC(?, 2) | 8 | Да |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- rgCoupons_GEN_ID (1)

## rgDCWebOfficeTransaction

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| ItemID | INTEGER | 4 | Да |  |
| DateTime | TIMESTAMP | 8 | Да |  |
| CardCode | VARCHAR | 400 | Да |  |
| CardHolder | VARCHAR | 400 | Да |  |
| RestID | VARCHAR | 38 | Да |  |
| OrderID | VARCHAR | 38 | Да |  |
| Amount | NUMERIC(?, 2) | 8 | Да |  |
| CashAmount | NUMERIC(?, 2) | 8 | Да |  |
| Discount | NUMERIC(?, 2) | 8 | Да |  |
| UsedBonuses | NUMERIC(?, 2) | 8 | Да |  |
| BonusesRest | NUMERIC(?, 2) | 8 | Да |  |
| AddedBonuses | NUMERIC(?, 2) | 8 | Да |  |
| Positions | BLOB | 8 | Да |  |
| TransportData | BLOB | 8 | Да |  |
| FR_RegNumber | VARCHAR | 38 | Да |  |
| FR_INN | VARCHAR | 48 | Да |  |
| FR_OFD_Name | VARCHAR | 400 | Да |  |
| FR_FNRegNumber | VARCHAR | 38 | Да |  |
| FR_ChequeNumber | INTEGER | 4 | Да |  |
| FR_FiscalNumber | INTEGER | 4 | Да |  |
| FR_ChequeSign | VARCHAR | 38 | Да |  |
| Closed | TIMESTAMP | 8 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- rgDCWebOfficeTransaction_BI (1)

## rgDebts

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| RgDebtID | INTEGER | 4 | Да | PRIMARY KEY rgDebts_PK |
| Date | TIMESTAMP | 8 | Да |  |
| DocTypeID | INTEGER | 4 | Да | → sysDocTypes.DocTypeID |
| DocID | INTEGER | 4 | Да |  |
| DocPositionID | INTEGER | 4 | Да |  |
| PartnerID | INTEGER | 4 | Да | → dcPartners.PartnerID |
| Amount | NUMERIC(?, 2) | 8 | Да |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- rgDebtsGenID (1)

## rgFuels

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| FuelRegID | INTEGER | 4 | Да | PRIMARY KEY INTEG_544 |
| Instant | TIMESTAMP | 8 | Да |  |
| SessionID | INTEGER | 4 | Да | → sysSessions.SessionID |
| DocTypeID | INTEGER | 4 | Да | → sysDocTypes.DocTypeID |
| FuelID | INTEGER | 4 | Да | → dcFuels.FuelID |
| TankID | INTEGER | 4 | Да | → dcTanks.TankID |
| DocID | INTEGER | 4 | Да |  |
| Volume | NUMERIC(?, 2) | 8 | Да |  |
| Mass | NUMERIC(?, 2) | 8 | Да |  |
| Density | NUMERIC(?, 4) | 8 | Да |  |
| Price | NUMERIC(?, 2) | 8 | — |  |
| PricePump | NUMERIC(?, 2) | 8 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- rgTrFuelsGenID (1)

## rgItemRests

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| rgItemRestID | INTEGER | 4 | Да | PRIMARY KEY rgItemRests_PK |
| Date | TIMESTAMP | 8 | Да |  |
| DocTypeID | INTEGER | 4 | Да | → sysDocTypes.DocTypeID |
| DocID | INTEGER | 4 | Да |  |
| DocPositionID | INTEGER | 4 | Да |  |
| StorageID | INTEGER | 4 | Да | → dcStorages.StorageID |
| ItemID | INTEGER | 4 | Да | → dcItems.ItemID |
| Quantity | NUMERIC(?, 3) | 8 | Да |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- rgItemRestsGenID (1)

## rgItemRestsChange

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| rgItemRestID | INTEGER | 4 | Да | PRIMARY KEY rgItemRestsChange_PK |
| Date | TIMESTAMP | 8 | Да |  |
| DocTypeID | INTEGER | 4 | Да | → sysDocTypes.DocTypeID |
| DocID | INTEGER | 4 | Да |  |
| DocPositionID | INTEGER | 4 | Да |  |
| StorageID | INTEGER | 4 | Да | → dcStorages.StorageID |
| ItemID | INTEGER | 4 | Да | → dcItems.ItemID |
| Quantity | NUMERIC(?, 3) | 8 | Да |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- rgItemRestsChangeGenID (1)

## rgLimits

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| LimitID | INTEGER | 4 | Да | PRIMARY KEY rgLimits_PK |
| Date | TIMESTAMP | 8 | Да |  |
| DocTypeID | INTEGER | 4 | Да | → sysDocTypes.DocTypeID |
| DocID | INTEGER | 4 | Да |  |
| DocPositionID | INTEGER | 4 | Да |  |
| AgentID | INTEGER | 4 | Да | → dcAgents.AgentID |
| Amount | NUMERIC(?, 2) | 8 | Да |  |
| GroupID | INTEGER | 4 | Да |  |
| PartnerID | INTEGER | 4 | Да | → dcPartners.PartnerID |

Триггеры и их коды RDB$TRIGGER_TYPE

- rgLimitsGenID (1)
- rgLimits_BIU10 (17)

## rgOEMediaTransaction

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| ItemID | INTEGER | 4 | Да |  |
| AuthCode | VARCHAR | 28 | Да |  |
| UID | VARCHAR | 38 | Да |  |
| CardNum | VARCHAR | 80 | Да |  |
| RRN | VARCHAR | 80 | Да |  |
| Name | VARCHAR | 200 | Да |  |
| FullName | VARCHAR | 400 | Да |  |
| UnitPrice | INTEGER | 4 | Да |  |
| UnitPriceDisc | INTEGER | 4 | Да |  |
| Volume | INTEGER | 4 | Да |  |
| VolumeDisc | INTEGER | 4 | Да |  |
| Amount | INTEGER | 4 | Да |  |
| NDSAmount | INTEGER | 4 | Да |  |
| DiscountAmount | INTEGER | 4 | Да |  |
| Tax | NUMERIC(?, 2) | 8 | Да |  |
| Discount | INTEGER | 4 | Да |  |
| CheckNum | VARCHAR | 60 | Да |  |
| QueryCode | INTEGER | 4 | Да |  |
| SessionNum | INTEGER | 4 | Да |  |
| DateTime | TIMESTAMP | 8 | Да |  |
| TotalPayment | INTEGER | 4 | Да |  |
| DiscountByCheck | INTEGER | 4 | Да |  |
| UnitLocation | VARCHAR | 400 | Да |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- rgOEMediaTransaction_BI (1)

## rgOfficeBonuses

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| OfficeBonusID | INTEGER | 4 | Да | PRIMARY KEY PK_rgOfficeBonuses |
| Date | TIMESTAMP | 8 | Да |  |
| DocID | INTEGER | 4 | — |  |
| DocTypeID | INTEGER | 4 | — |  |
| CardCode | VARCHAR | 160 | Да |  |
| BonusAcumulation | NUMERIC(?, 2) | 8 | Да |  |
| Volume | NUMERIC(?, 2) | 8 | — |  |
| Amount | NUMERIC(?, 2) | 8 | — |  |
| Price | NUMERIC(?, 2) | 8 | — |  |
| AmountByBonuses | NUMERIC(?, 2) | 8 | — |  |
| VolumeByBonuses | NUMERIC(?, 2) | 8 | — |  |
| AmountByCash | NUMERIC(?, 2) | 8 | — |  |
| VolumeByCash | NUMERIC(?, 2) | 8 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- rgOfficeBonuses_BI (1)

## rgSpasiboTransaction

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| SpasiboTransactionID | INTEGER | 4 | Да | PRIMARY KEY PK_rgSpasiboTransaction |
| transactionId | VARCHAR | 200 | Да |  |
| receiptId | VARCHAR | 200 | Да |  |
| transactionType | INTEGER | 4 | Да |  |
| dateTime | TIMESTAMP | 8 | Да |  |
| transactionMode | INTEGER | 4 | Да |  |
| reverseStatus | INTEGER | 4 | Да |  |
| transactionAmount | NUMERIC(?, 2) | 8 | — |  |
| clientID | VARCHAR | 512 | Да |  |
| clientIDType | INTEGER | 4 | Да |  |
| PAN4 | VARCHAR | 76 | Да |  |
| terminal | VARCHAR | 400 | Да |  |
| location | VARCHAR | 200 | Да |  |
| partnerId | VARCHAR | 72 | Да |  |
| BNSChange | NUMERIC(?, 2) | 8 | Да |  |
| BNSDelayChange | NUMERIC(?, 2) | 8 | — |  |
| unloadNeed | INTEGER | 4 | Да |  |
| chequeNum | INTEGER | 4 | Да |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- rgSpasiboTransaction_BI (1)

## syncData

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| id | INTEGER | 4 | Да | PRIMARY KEY PK_SYNCDATA |
| syncType | VARCHAR | 200 | Да |  |
| syncData | VARCHAR | 32000 | Да |  |
| syncTime | TIMESTAMP | 8 | — |  |
| officeSyncTime | BIGINT | 8 | Да |  |
| entityType | VARCHAR | 200 | Да |  |
| createDate | TIMESTAMP | 8 | — |  |
| basicEntityId | VARCHAR | 144 | — |  |
| synchronizationId | VARCHAR | 144 | — |  |
| oparationType | SMALLINT | 2 | Да |  |
| applied | SMALLINT | 2 | — |  |
| shortDescription | VARCHAR | 400 | — |  |
| equalityField | SMALLINT | 2 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- SYSSYNCDATA_BI (1)

## syncGlobalErrors

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| createDate | TIMESTAMP | 8 | Да |  |
| errorMessage | VARCHAR | 2000 | — |  |
| errorName | VARCHAR | 80 | — |  |
| status | SMALLINT | 2 | — |  |
| basicEntityId | VARCHAR | 144 | — |  |
| errorEntityId | VARCHAR | 144 | — |  |

## sysComponentVersions

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| ComponentID | INTEGER | 4 | Да | PRIMARY KEY INTEG_545 |
| Name | VARCHAR | 200 | Да |  |
| BaseVersion | INTEGER | 4 | Да |  |
| Description | VARCHAR | 4004 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- sysComponentVersionsLock (113)

## sysConsts

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| ConstID | INTEGER | 4 | Да | PRIMARY KEY sysConsts_PK |
| Name | VARCHAR | 200 | Да |  |
| Value | INTEGER | 4 | Да |  |
| LookupSQL | VARCHAR | 400 | Да |  |
| TableName | VARCHAR | 80 | Да |  |
| IDFieldName | VARCHAR | 80 | Да |  |
| Rem | VARCHAR | 2000 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- sysConstsBU (3)
- sysConstsGenID (1)
- sysConstsLock (25)
- sysConstsLockID (3)

## sysDataChangeLogTables

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| DataChangeLogTableID | INTEGER | 4 | Да | PRIMARY KEY sysDataChangeLogTables_PK |
| Name | VARCHAR | 200 | Да |  |
| Rem | VARCHAR | 2000 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- sysDataChangeLogTablesGenID (1)
- sysDataChangeLogTablesLock (113)
- sysDataChangeLogTablesLockID (3)

## sysDataChangeLogs

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| DataChangeLogID | INTEGER | 4 | Да | PRIMARY KEY sysDataChangeLogs_PK |
| DataChangeLogTableID | INTEGER | 4 | Да | → sysDataChangeLogTables.DataChangeLogTableID |
| RecordID | INTEGER | 4 | Да |  |
| DataChangeTypeID | INTEGER | 4 | Да | → sysDataChangeTypes.DataChangeTypeID |
| ConnectionID | INTEGER | 4 | Да |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- sysDataChangeLogsAI (2)
- sysDataChangeLogsBI (1)
- sysDataChangeLogsGenID (1)
- sysDataChangeLogsLock (3)

## sysDataChangeTypes

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| DataChangeTypeID | INTEGER | 4 | Да | PRIMARY KEY sysDataChangeTypes_PK |
| Name | VARCHAR | 200 | Да |  |
| Rem | VARCHAR | 2000 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- sysDataChangeTypesGenID (1)
- sysDataChangeTypesLock (113)
- sysDataChangeTypesLockID (3)

## sysDescriptions

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| DescriptionID | INTEGER | 4 | Да | PRIMARY KEY sysDescriptions_PK |
| Description | BLOB | 8 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- sysDescriptionsGenID (1)
- sysDescriptionsLock (113)
- sysDescriptionsLockID (3)

## sysDocTypes

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| DocTypeID | INTEGER | 4 | Да | PRIMARY KEY sysDocTypes_PK |
| Name | VARCHAR | 200 | Да |  |
| Rem | VARCHAR | 2000 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- sysDocTypesConstsCheck (5)
- sysDocTypesGenID (1)
- sysDocTypesLock (113)
- sysDocTypesLockID (3)

## sysDuctTypes

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| DuctTypeID | INTEGER | 4 | Да | PRIMARY KEY sysDuctTypes_PK |
| Name | VARCHAR | 200 | Да |  |
| Hash | CHAR | 32 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- sysDuctTypesGenHash (17)
- sysDuctTypesLock (113)

## sysEventCategores

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| EventCategoryID | INTEGER | 4 | Да | PRIMARY KEY sysEventCategores_PK |
| EventCategoryName | VARCHAR | 200 | — |  |
| Color | INTEGER | 4 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- dcEventCategoresLockID (3)
- sysEventCategoresGenID (1)
- sysEventCategoresLock (113)

## sysEvents

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| EventID | INTEGER | 4 | Да | PRIMARY KEY sysEvents_PK |
| DateTime | TIMESTAMP | 8 | Да |  |
| EventCategoryID | INTEGER | 4 | Да | → sysEventCategores.EventCategoryID |
| EventString | VARCHAR | 4004 | — |  |
| ComputerName | VARCHAR | 60 | — |  |
| Hash | CHAR | 32 | Да |  |
| EventSource | VARCHAR | 400 | — |  |
| EventObject | VARCHAR | 400 | — |  |
| OrderId | VARCHAR | 38 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- dcEventsSysLock (3)
- sysEventsGenHash (1)
- sysEventsGenID (1)

## sysExportExceptions

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| ExportExceptionID | INTEGER | 4 | Да | PRIMARY KEY sysExportExceptions_PK |
| TableName | VARCHAR | 80 | Да |  |
| FieldName | VARCHAR | 80 | Да |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- sysExportExceptions_BI (1)

## sysFFDItemSigns

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| ItemSignID | INTEGER | 4 | Да | PRIMARY KEY PK_sysFFDItemSigns |
| SignName | VARCHAR | 400 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- sysFFDItemSignsLock (113)

## sysLocalSessions

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| LocalSessionID | INTEGER | 4 | Да | PRIMARY KEY INTEG_546 |
| SessionID | INTEGER | 4 | Да | → sysSessions.SessionID |
| WorkbenchID | INTEGER | 4 | Да | → sysWorkbenchs.WorkbenchID |
| UserID | INTEGER | 4 | — | → sysUsers.UserID |
| StartDateTime | TIMESTAMP | 8 | Да |  |
| EndDateTime | TIMESTAMP | 8 | — |  |
| RegFault | INTEGER | 4 | Да |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- sysLocalSessionsIDTr (1)

## sysModules

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| ModuleID | INTEGER | 4 | Да | PRIMARY KEY PK_sysModules |
| Name | VARCHAR | 200 | Да |  |
| PluginID | VARCHAR | 38 | Да |  |
| ReadLaw | INTEGER | 4 | Да |  |
| WriteLaw | INTEGER | 4 | Да |  |
| WriteMask | INTEGER | 4 | Да |  |
| KeyProgList | VARCHAR | 400 | Да |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- sysModules_AI0 (2)
- sysModules_BI (1)

## sysSessions

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| SessionID | INTEGER | 4 | Да | PRIMARY KEY Sessions_PK |
| SessionNum | INTEGER | 4 | Да |  |
| UserName | VARCHAR | 200 | Да |  |
| StartDateTime | TIMESTAMP | 8 | Да |  |
| EndDateTime | TIMESTAMP | 8 | — |  |
| RegFault | INTEGER | 4 | Да |  |
| UserID | INTEGER | 4 | Да | → sysUsers.UserID |
| Deleted | INTEGER | 4 | Да |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- dcSessionsLockID (3)
- rgItemRestsChangeTr (2)
- sysSessionsCreateSesCashTr (2)
- sysSessionsCreateSesItemPrices (2)
- sysSessionsGenID (1)
- sysSessionsGenNum (1)
- sysSessionsTrCreateSesDucts (2)
- sysSessionsTrCreateSesHoses (2)
- sysSessionsTrCreateSesTanks (2)
- sysSessionsTrOrderNumReset (2)

## sysUsers

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| UserID | INTEGER | 4 | Да | PRIMARY KEY sysUsers_PK |
| Login | VARCHAR | 80 | Да |  |
| PswHash | VARCHAR | 256 | Да |  |
| Name | VARCHAR | 200 | Да |  |
| FirstName | VARCHAR | 200 | Да |  |
| SecondName | VARCHAR | 200 | Да |  |
| Deleted | INTEGER | 4 | Да |  |
| Hash | CHAR | 32 | — |  |
| ExtCode | VARCHAR | 60 | — |  |
| INN | VARCHAR | 48 | — |  |
| Psw | VARCHAR | 256 | — |  |
| SecurityData | BLOB | 8 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- sysUsersBIU (17)
- sysUsersGenHash (17)
- sysUsersGenID (1)
- sysUsersSysLock (27)
- sysUsers_AI0 (2)

## sysUsersLaw

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| UserLawID | INTEGER | 4 | Да | PRIMARY KEY PK_sysUsersLaw |
| ModuleID | INTEGER | 4 | Да | → sysModules.ModuleID |
| UserID | INTEGER | 4 | Да | → sysUsers.UserID |
| ReadLaw | INTEGER | 4 | Да |  |
| WriteLaw | INTEGER | 4 | Да |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- sysUsersLaw_BI (1)

## sysWorkbenchTypes

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| WorkbenchTypeID | INTEGER | 4 | Да | PRIMARY KEY INTEG_547 |
| Name | VARCHAR | 200 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- sysWorkbenchTypesSysLockTr (113)

## sysWorkbenchs

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| WorkbenchID | INTEGER | 4 | Да | PRIMARY KEY INTEG_548 |
| Name | VARCHAR | 200 | Да |  |
| WorkbenchTypeID | INTEGER | 4 | — | → sysWorkbenchTypes.WorkbenchTypeID |
| ComputerName | VARCHAR | 200 | Да |  |
| GUID | VARCHAR | 38 | Да |  |
| Deleted | INTEGER | 4 | Да |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- sysWorkbenchsIDTr (1)

## trFastTradeD

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| FastTradeDID | INTEGER | 4 | — | PRIMARY KEY trFastTradeD_PK |
| FastTradeHID | INTEGER | 4 | Да | → trFastTradeH.FastTradeHID |
| ItemID | INTEGER | 4 | Да | → dcItems.ItemID |
| ItemUnitID | INTEGER | 4 | Да | → dcItemUnits.ItemUnitID |
| Quantity | NUMERIC(?, 3) | 8 | Да |  |
| Price | NUMERIC(?, 2) | 8 | Да |  |
| Amount | NUMERIC(?, 2) | 8 | Да |  |
| NdsID | INTEGER | 4 | Да | → dcNds.NdsID |
| NdsAmount | NUMERIC(?, 2) | 8 | Да |  |
| NpID | INTEGER | 4 | Да | → dcNp.NpID |
| NpAmount | NUMERIC(?, 2) | 8 | Да |  |
| Total | NUMERIC(?, 2) | 8 | Да |  |
| FFDItemSignID | INTEGER | 4 | Да | → sysFFDItemSigns.ItemSignID |
| MonitoringCode | VARCHAR | 800 | Да |  |
| MarkingStatus | INTEGER | 4 | Да |  |
| PriceBase | NUMERIC(?, 2) | 8 | Да |  |
| AmountCashless | NUMERIC(?, 2) | 8 | Да |  |
| AmountCash | NUMERIC(?, 2) | 8 | Да |  |
| AmountDiscount | NUMERIC(?, 2) | 8 | Да |  |
| AmountBonuses | NUMERIC(?, 2) | 8 | Да |  |
| AccruedBonuses | NUMERIC(?, 2) | 8 | Да |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- trFastTradeDBIU (17)
- trFastTradeDDataChangeLog (114)
- trFastTradeDGenID (1)
- trFastTradeDLockID (3)

## trFastTradeH

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| FastTradeHID | INTEGER | 4 | — | PRIMARY KEY trFastTradeH_PK |
| SessionID | INTEGER | 4 | Да | → sysSessions.SessionID |
| IsReturn | INTEGER | 4 | Да | → dcBooleans.BooleanID |
| NDoc | INTEGER | 4 | Да |  |
| DateDoc | TIMESTAMP | 8 | Да |  |
| CashID | INTEGER | 4 | Да | → dcCashes.CashID |
| PriceID | INTEGER | 4 | Да | → dcPrices.PriceID |
| PartnerID | INTEGER | 4 | Да | → dcPartners.PartnerID |
| StorageID | INTEGER | 4 | Да | → dcStorages.StorageID |
| Rem | VARCHAR | 2000 | — |  |
| WithinNDS | INTEGER | 4 | Да | → dcBooleans.BooleanID |
| AgentID | INTEGER | 4 | Да | → dcAgents.AgentID |
| PaymentModeID | INTEGER | 4 | Да | → dcPaymentModes.PaymentModeID |
| LocalSessionID | INTEGER | 4 | Да | → sysLocalSessions.LocalSessionID |
| NDocSession | INTEGER | 4 | Да |  |
| AmountCashless | NUMERIC(?, 2) | 8 | Да |  |
| AmountCash | NUMERIC(?, 2) | 8 | Да |  |
| AmountDiscount | NUMERIC(?, 2) | 8 | Да |  |
| AmountBonuses | NUMERIC(?, 2) | 8 | Да |  |
| Status | INTEGER | 4 | Да |  |
| PointSaleID | INTEGER | 4 | Да |  |
| FiscalNumber | INTEGER | 4 | Да |  |
| FNRegNumber | VARCHAR | 38 | Да |  |
| AccruedBonuses | NUMERIC(?, 2) | 8 | Да |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- trFastTradeHAIUD (114)
- trFastTradeHBI (1)
- trFastTradeHBU (3)
- trFastTradeHDataChangeLog (114)
- trFastTradeHGenID (1)
- trFastTradeHLockID (3)
- trFastTradeHSessionIDCheck (1)

## trInActD

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| InActDID | INTEGER | 4 | Да | PRIMARY KEY trInActD_PK |
| InActHID | INTEGER | 4 | Да | → trInActH.InActHID |
| ItemID | INTEGER | 4 | Да | → dcItems.ItemID |
| ItemUnitID | INTEGER | 4 | Да | → dcItemUnits.ItemUnitID |
| Quantity | NUMERIC(?, 3) | 8 | Да |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- trInActDBIU (17)
- trInActDDataChangeLog (114)
- trInActDGenID (1)
- trInActDLockID (3)

## trInActH

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| InActHID | INTEGER | 4 | Да | PRIMARY KEY trInActH_PK |
| NDoc | INTEGER | 4 | Да |  |
| DateDoc | TIMESTAMP | 8 | Да |  |
| StorageID | INTEGER | 4 | Да | → dcStorages.StorageID |
| Rem | VARCHAR | 2000 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- trInActHAIUD (114)
- trInActHBI (1)
- trInActHDataChangeLog (114)
- trInActHGenID (1)
- trInActHLockID (3)

## trInBillD

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| InBillDID | INTEGER | 4 | — | PRIMARY KEY trInBillD_PK |
| InBillHID | INTEGER | 4 | Да | → trInBillH.InBillHID |
| ItemID | INTEGER | 4 | Да | → dcItems.ItemID |
| ItemUnitID | INTEGER | 4 | Да | → dcItemUnits.ItemUnitID |
| Quantity | NUMERIC(?, 3) | 8 | Да |  |
| Price | NUMERIC(?, 2) | 8 | Да |  |
| Amount | NUMERIC(?, 2) | 8 | Да |  |
| NdsID | INTEGER | 4 | Да | → dcNds.NdsID |
| NdsAmount | NUMERIC(?, 2) | 8 | Да |  |
| NpID | INTEGER | 4 | Да | → dcNp.NpID |
| NpAmount | NUMERIC(?, 2) | 8 | Да |  |
| Total | NUMERIC(?, 2) | 8 | Да |  |
| synchronizationId | VARCHAR | 144 | — |  |
| modifyDate | BIGINT | 8 | — |  |
| synchronizationDate | TIMESTAMP | 8 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- trInBillDBIU (17)
- trInBillDDataChangeLog (114)
- trInBillDGenID (1)
- trInBillDLockID (3)

## trInBillH

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| InBillHID | INTEGER | 4 | — | PRIMARY KEY trInBillH_PK |
| IsReturn | INTEGER | 4 | Да | → dcBooleans.BooleanID |
| NDoc | INTEGER | 4 | Да |  |
| DateDoc | TIMESTAMP | 8 | Да |  |
| PriceID | INTEGER | 4 | Да | → dcPrices.PriceID |
| PartnerID | INTEGER | 4 | Да | → dcPartners.PartnerID |
| StorageID | INTEGER | 4 | Да | → dcStorages.StorageID |
| Rem | VARCHAR | 2000 | — |  |
| WithinNDS | INTEGER | 4 | Да | → dcBooleans.BooleanID |
| synchronizationId | VARCHAR | 144 | — |  |
| modifyDate | BIGINT | 8 | — |  |
| synchronizationDate | TIMESTAMP | 8 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- trInBillHAIUD (114)
- trInBillHBI (1)
- trInBillHDataChangeLog (114)
- trInBillHGenID (1)
- trInBillHLockID (3)

## trItemRestD

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| ItemRestDID | INTEGER | 4 | — | PRIMARY KEY trItemRestD_PK |
| ItemRestHID | INTEGER | 4 | Да | → trItemRestH.ItemRestHID |
| ItemID | INTEGER | 4 | Да | → dcItems.ItemID |
| ItemUnitID | INTEGER | 4 | Да | → dcItemUnits.ItemUnitID |
| Quantity | NUMERIC(?, 3) | 8 | Да |  |
| Price | NUMERIC(?, 2) | 8 | Да |  |
| Amount | NUMERIC(?, 2) | 8 | Да |  |
| NdsID | INTEGER | 4 | Да | → dcNds.NdsID |
| NdsAmount | NUMERIC(?, 2) | 8 | Да |  |
| NpID | INTEGER | 4 | Да | → dcNp.NpID |
| NpAmount | NUMERIC(?, 2) | 8 | Да |  |
| Total | NUMERIC(?, 2) | 8 | Да |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- trItemRestDBIU (17)
- trItemRestDDataChangeLog (114)
- trItemRestDGenID (1)
- trItemRestDLockID (3)

## trItemRestH

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| ItemRestHID | INTEGER | 4 | — | PRIMARY KEY trItemRestH_PK |
| NDoc | INTEGER | 4 | Да |  |
| DateDoc | TIMESTAMP | 8 | Да |  |
| PriceID | INTEGER | 4 | Да | → dcPrices.PriceID |
| PartnerID | INTEGER | 4 | Да | → dcPartners.PartnerID |
| StorageID | INTEGER | 4 | Да | → dcStorages.StorageID |
| Rem | VARCHAR | 2000 | — |  |
| WithinNDS | INTEGER | 4 | Да | → dcBooleans.BooleanID |

Триггеры и их коды RDB$TRIGGER_TYPE

- trItemRestHAIUD (114)
- trItemRestHBI (1)
- trItemRestHDataChangeLog (114)
- trItemRestHGenID (1)
- trItemRestHLockID (3)

## trMoveItemD

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| MoveItemDID | INTEGER | 4 | Да | PRIMARY KEY trMoveItemD_PK |
| MoveItemHID | INTEGER | 4 | Да | → trMoveItemH.MoveItemHID |
| ItemID | INTEGER | 4 | Да | → dcItems.ItemID |
| ItemUnitID | INTEGER | 4 | Да | → dcItemUnits.ItemUnitID |
| Quantity | NUMERIC(?, 3) | 8 | Да |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- trMoveItemDBIU (17)
- trMoveItemDDataChangeLog (114)
- trMoveItemDGenID (1)
- trMoveItemDLockID (3)

## trMoveItemH

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| MoveItemHID | INTEGER | 4 | Да | PRIMARY KEY trMoveItemH_PK |
| NDoc | INTEGER | 4 | Да |  |
| DateDoc | TIMESTAMP | 8 | Да |  |
| SrcStorageID | INTEGER | 4 | Да | → dcStorages.StorageID |
| DstStorageID | INTEGER | 4 | Да | → dcStorages.StorageID |
| Rem | VARCHAR | 2000 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- trMoveItemHAIUD (114)
- trMoveItemHBI (1)
- trMoveItemHDataChangeLog (114)
- trMoveItemHGenID (1)
- trMoveItemHLockID (3)

## trOutActD

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| OutActDID | INTEGER | 4 | — | PRIMARY KEY trOutActD_PK |
| OutActHID | INTEGER | 4 | Да | → trOutActH.OutActHID |
| ItemID | INTEGER | 4 | Да | → dcItems.ItemID |
| ItemUnitID | INTEGER | 4 | Да | → dcItemUnits.ItemUnitID |
| Quantity | NUMERIC(?, 3) | 8 | Да |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- trOutActDBIU (17)
- trOutActDDataChangeLog (114)
- trOutActDGenID (1)
- trOutActDLockID (3)

## trOutActH

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| OutActHID | INTEGER | 4 | Да | PRIMARY KEY trOutActH_PK |
| NDoc | INTEGER | 4 | Да |  |
| DateDoc | TIMESTAMP | 8 | Да |  |
| StorageID | INTEGER | 4 | Да | → dcStorages.StorageID |
| Rem | VARCHAR | 2000 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- trOutActHAIUD (114)
- trOutActHBI (1)
- trOutActHDataChangeLog (114)
- trOutActHGenID (1)
- trOutActHLockID (3)

## trOutBillD

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| OutBillDID | INTEGER | 4 | — | PRIMARY KEY trOutBillD_PK |
| OutBillHID | INTEGER | 4 | Да | → trOutBillH.OutBillHID |
| ItemID | INTEGER | 4 | Да | → dcItems.ItemID |
| ItemUnitID | INTEGER | 4 | Да | → dcItemUnits.ItemUnitID |
| Quantity | NUMERIC(?, 3) | 8 | Да |  |
| Price | NUMERIC(?, 2) | 8 | Да |  |
| Amount | NUMERIC(?, 2) | 8 | Да |  |
| NdsID | INTEGER | 4 | Да | → dcNds.NdsID |
| NdsAmount | NUMERIC(?, 2) | 8 | Да |  |
| NpID | INTEGER | 4 | Да | → dcNp.NpID |
| NpAmount | NUMERIC(?, 2) | 8 | Да |  |
| Total | NUMERIC(?, 2) | 8 | Да |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- trOutBillDBIU (17)
- trOutBillDDataChangeLog (114)
- trOutBillDGenID (1)
- trOutBillDLockID (3)

## trOutBillH

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| OutBillHID | INTEGER | 4 | Да | PRIMARY KEY trOutBillH_PK |
| IsReturn | INTEGER | 4 | Да | → dcBooleans.BooleanID |
| NDoc | INTEGER | 4 | Да |  |
| DateDoc | TIMESTAMP | 8 | Да |  |
| PriceID | INTEGER | 4 | Да | → dcPrices.PriceID |
| PartnerID | INTEGER | 4 | Да | → dcPartners.PartnerID |
| StorageID | INTEGER | 4 | Да | → dcStorages.StorageID |
| Rem | VARCHAR | 2000 | — |  |
| WithinNDS | INTEGER | 4 | Да | → dcBooleans.BooleanID |

Триггеры и их коды RDB$TRIGGER_TYPE

- trOutBillHAIUD (114)
- trOutBillHBI (1)
- trOutBillHDataChangeLog (114)
- trOutBillHGenID (1)
- trOutBillHLockID (3)

## trPostponedItem

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| FastTradeDID | INTEGER | 4 | — | PRIMARY KEY trPostponedItem_PK |
| ItemID | INTEGER | 4 | Да |  |
| ItemUnitID | INTEGER | 4 | Да |  |
| Quantity | NUMERIC(?, 3) | 8 | Да |  |
| Price | NUMERIC(?, 2) | 8 | Да |  |
| Amount | NUMERIC(?, 2) | 8 | Да |  |
| NdsID | INTEGER | 4 | Да |  |
| NdsAmount | NUMERIC(?, 2) | 8 | Да |  |
| NpID | INTEGER | 4 | Да |  |
| NpAmount | NUMERIC(?, 2) | 8 | Да |  |
| Total | NUMERIC(?, 2) | 8 | Да |  |
| FFDItemSignID | INTEGER | 4 | Да |  |
| MonitoringCode | VARCHAR | 800 | Да |  |
| BasketID | INTEGER | 4 | — |  |
| MarkingStatus | INTEGER | 4 | — |  |
| NamePC | VARCHAR | 400 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- trPostponedItemGenID (1)

## trSesItemPrices

| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |
|---|---|---:|:---:|---|
| SesItemPriceID | INTEGER | 4 | Да | PRIMARY KEY PK_trSesItemPrices |
| SessionID | INTEGER | 4 | — | → sysSessions.SessionID |
| ItemID | INTEGER | 4 | — |  |
| PriceID | INTEGER | 4 | — |  |
| Value | NUMERIC(?, 2) | 8 | — |  |

Триггеры и их коды RDB$TRIGGER_TYPE

- trSesItemPricesGenID (1)
- trSesItemPricesLockID (3)

<a id="procedures"></a>
## Процедуры

Указаны имена и параметры. Выгрузка не содержит исходного кода или правил вызова.

| Имя | Вход | Выход |
|---|---|---|
| AutoSesCashCollect | SessionID INTEGER | — |
| CleanCashes | FinalSessionsID INTEGER, ServiceSessionID INTEGER, FinalSessionDate TIMESTAMP | — |
| FullClearDoc | — | — |
| GetRecID | TableName VARCHAR, Hash VARCHAR, Fields VARCHAR, Values VARCHAR | ID INTEGER |
| ItemRestChange | — | — |
| SessionFolging | FinalFolgingSession INTEGER, FinalFolgingSessionDateTime TIMESTAMP | — |
| SetProgConfig | inName VARCHAR, inBool INTEGER, inInt INTEGER, inStr VARCHAR | — |
| cleanDebt | DATE2 TIMESTAMP | — |
| cleanItemRest | DATE2 TIMESTAMP | — |
| cleanOther | DATE2 TIMESTAMP | — |
| flHoseRecalculation | — | — |
| pmDoOrder | DocID INTEGER, AgentID INTEGER, IsCash INTEGER, DocTypeID INTEGER, PartnerID INTEGER, FuelID INTEGER, Amount NUMERIC(?, 2), CashID INTEGER, DocDateTime TIMESTAMP, CashName VARCHAR, Encash NUMERIC(?, 2), Change NUMERIC(?, 2) | — |
| sysOnDataDelete | RecordID INTEGER, TableName VARCHAR | — |
| sysOnDataInsert | RecordID INTEGER, TableName VARCHAR | — |
| sysOnDataUpdate | RecordID INTEGER, TableName VARCHAR | — |
| trDoDebtRest | DocID INTEGER | — |
| trDoFastTrade | DocID INTEGER | — |
| trDoInAct | DocID INTEGER | — |
| trDoInBill | DocID INTEGER | — |
| trDoItemRest | DocID INTEGER | — |
| trDoMoveItem | DocID INTEGER | — |
| trDoOutAct | DocID INTEGER | — |
| trDoOutBill | DocID INTEGER | — |
