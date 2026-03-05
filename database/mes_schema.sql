-- ============================================================
-- MES (Manufacturing Execution System) Database Schema
-- Created: 2026-03-02
-- Description: Core tables for MES with full traceability support
-- ============================================================

-- Drop tables in reverse dependency order (if re-running)
DROP TABLE IF EXISTS TraceHistory;
DROP TABLE IF EXISTS ProductionLog;
DROP TABLE IF EXISTS MaterialInput;
DROP TABLE IF EXISTS WorkOrder;
DROP TABLE IF EXISTS Product;
DROP TABLE IF EXISTS Shift;
DROP TABLE IF EXISTS Line;

-- ============================================================
-- 1. LINE - Dây chuyền sản xuất
-- ============================================================
CREATE TABLE Line (
    LineId        INT             NOT NULL IDENTITY(1,1),
    LineCode      NVARCHAR(50)    NOT NULL,
    LineName      NVARCHAR(200)   NOT NULL,
    Location      NVARCHAR(200)   NULL,
    Status        NVARCHAR(20)    NOT NULL DEFAULT 'Active',  -- Active | Inactive | Maintenance
    CreatedAt     DATETIME2       NOT NULL DEFAULT GETDATE(),
    UpdatedAt     DATETIME2       NOT NULL DEFAULT GETDATE(),

    CONSTRAINT PK_Line          PRIMARY KEY (LineId),
    CONSTRAINT UQ_Line_Code     UNIQUE      (LineCode),
    CONSTRAINT CK_Line_Status   CHECK       (Status IN ('Active', 'Inactive', 'Maintenance'))
);

-- ============================================================
-- 2. SHIFT - Ca làm việc
-- ============================================================
CREATE TABLE Shift (
    ShiftId       INT             NOT NULL IDENTITY(1,1),
    ShiftCode     NVARCHAR(50)    NOT NULL,
    ShiftName     NVARCHAR(100)   NOT NULL,
    StartTime     TIME            NOT NULL,
    EndTime       TIME            NOT NULL,
    IsOvernight   BIT             NOT NULL DEFAULT 0,  -- 1 nếu ca vắt qua nửa đêm
    CreatedAt     DATETIME2       NOT NULL DEFAULT GETDATE(),

    CONSTRAINT PK_Shift         PRIMARY KEY (ShiftId),
    CONSTRAINT UQ_Shift_Code    UNIQUE      (ShiftCode)
);

-- ============================================================
-- 3. PRODUCT - Sản phẩm
-- ============================================================
CREATE TABLE Product (
    ProductId       INT             NOT NULL IDENTITY(1,1),
    ProductCode     NVARCHAR(100)   NOT NULL,
    ProductName     NVARCHAR(300)   NOT NULL,
    Category        NVARCHAR(100)   NULL,
    Unit            NVARCHAR(20)    NOT NULL DEFAULT 'PCS',  -- PCS, KG, M, etc.
    StandardCycleTime   DECIMAL(10,3)   NULL,  -- giây/sản phẩm
    Description     NVARCHAR(MAX)   NULL,
    IsActive        BIT             NOT NULL DEFAULT 1,
    CreatedAt       DATETIME2       NOT NULL DEFAULT GETDATE(),
    UpdatedAt       DATETIME2       NOT NULL DEFAULT GETDATE(),

    CONSTRAINT PK_Product           PRIMARY KEY (ProductId),
    CONSTRAINT UQ_Product_Code      UNIQUE      (ProductCode)
);

-- ============================================================
-- 4. WORKORDER - Lệnh sản xuất
-- ============================================================
CREATE TABLE WorkOrder (
    WorkOrderId     INT             NOT NULL IDENTITY(1,1),
    WONumber        NVARCHAR(100)   NOT NULL,     -- Số lệnh SX (unique)
    ProductId       INT             NOT NULL,
    LineId          INT             NOT NULL,
    ShiftId         INT             NULL,         -- Ca được phân công (nullable)
    PlannedQty      DECIMAL(18,3)   NOT NULL,
    ActualQty       DECIMAL(18,3)   NOT NULL DEFAULT 0,
    ScrapQty        DECIMAL(18,3)   NOT NULL DEFAULT 0,
    Status          NVARCHAR(30)    NOT NULL DEFAULT 'Planned',
        -- Planned | Released | InProgress | Completed | Cancelled | OnHold
    PlannedStartAt  DATETIME2       NULL,
    PlannedEndAt    DATETIME2       NULL,
    ActualStartAt   DATETIME2       NULL,
    ActualEndAt     DATETIME2       NULL,
    Remark          NVARCHAR(MAX)   NULL,
    CreatedBy       NVARCHAR(100)   NULL,
    CreatedAt       DATETIME2       NOT NULL DEFAULT GETDATE(),
    UpdatedAt       DATETIME2       NOT NULL DEFAULT GETDATE(),

    CONSTRAINT PK_WorkOrder             PRIMARY KEY (WorkOrderId),
    CONSTRAINT UQ_WorkOrder_WONumber    UNIQUE      (WONumber),
    CONSTRAINT FK_WorkOrder_Product     FOREIGN KEY (ProductId)  REFERENCES Product(ProductId),
    CONSTRAINT FK_WorkOrder_Line        FOREIGN KEY (LineId)     REFERENCES Line(LineId),
    CONSTRAINT FK_WorkOrder_Shift       FOREIGN KEY (ShiftId)    REFERENCES Shift(ShiftId),
    CONSTRAINT CK_WorkOrder_Status      CHECK (Status IN (
        'Planned', 'Released', 'InProgress', 'Completed', 'Cancelled', 'OnHold'
    )),
    CONSTRAINT CK_WorkOrder_Qty         CHECK (PlannedQty > 0)
);

-- ============================================================
-- 5. MATERIAL INPUT - Nguyên vật liệu đầu vào theo WO
-- ============================================================
CREATE TABLE MaterialInput (
    MaterialInputId     INT             NOT NULL IDENTITY(1,1),
    WorkOrderId         INT             NOT NULL,
    MaterialCode        NVARCHAR(100)   NOT NULL,  -- Mã NVL / bán thành phẩm
    MaterialName        NVARCHAR(300)   NOT NULL,
    LotNumber           NVARCHAR(100)   NULL,       -- Số lô NVL (quan trọng cho truy vết)
    BatchNumber         NVARCHAR(100)   NULL,       -- Số mẻ (nếu có)
    Supplier            NVARCHAR(200)   NULL,
    PlannedQty          DECIMAL(18,3)   NOT NULL DEFAULT 0,
    ActualQty           DECIMAL(18,3)   NOT NULL DEFAULT 0,
    Unit                NVARCHAR(20)    NOT NULL DEFAULT 'PCS',
    InputAt             DATETIME2       NOT NULL DEFAULT GETDATE(),  -- Thời điểm cấp liệu
    InputBy             NVARCHAR(100)   NULL,
    StationCode         NVARCHAR(100)   NULL,   -- Vị trí / trạm đưa NVL vào
    Remark              NVARCHAR(MAX)   NULL,
    CreatedAt           DATETIME2       NOT NULL DEFAULT GETDATE(),

    CONSTRAINT PK_MaterialInput         PRIMARY KEY  (MaterialInputId),
    CONSTRAINT FK_MaterialInput_WO      FOREIGN KEY  (WorkOrderId) REFERENCES WorkOrder(WorkOrderId)
        ON DELETE CASCADE
);

CREATE INDEX IX_MaterialInput_WO        ON MaterialInput(WorkOrderId);
CREATE INDEX IX_MaterialInput_LotNo     ON MaterialInput(LotNumber);
CREATE INDEX IX_MaterialInput_Material  ON MaterialInput(MaterialCode);

-- ============================================================
-- 6. PRODUCTION LOG - Nhật ký sản xuất theo WO
-- ============================================================
CREATE TABLE ProductionLog (
    ProductionLogId     INT             NOT NULL IDENTITY(1,1),
    WorkOrderId         INT             NOT NULL,
    LineId              INT             NOT NULL,
    ShiftId             INT             NULL,
    LogTime             DATETIME2       NOT NULL DEFAULT GETDATE(),
    EventType           NVARCHAR(50)    NOT NULL,
    -- Start | Stop | Pause | Resume | Output | Scrap | QCPass | QCFail | Alarm | Note
    GoodQty             DECIMAL(18,3)   NOT NULL DEFAULT 0,
    ScrapQty            DECIMAL(18,3)   NOT NULL DEFAULT 0,
    SerialNumber        NVARCHAR(200)   NULL,  -- SN sản phẩm (nếu track theo đơn vị)
    OperatorId          NVARCHAR(100)   NULL,
    OperatorName        NVARCHAR(200)   NULL,
    StationCode         NVARCHAR(100)   NULL,
    MachineCode         NVARCHAR(100)   NULL,
    FailureCode         NVARCHAR(100)   NULL,  -- Mã lỗi (nếu EventType = Scrap / QCFail)
    FailureDesc         NVARCHAR(MAX)   NULL,
    Remark              NVARCHAR(MAX)   NULL,
    CreatedAt           DATETIME2       NOT NULL DEFAULT GETDATE(),

    CONSTRAINT PK_ProductionLog         PRIMARY KEY  (ProductionLogId),
    CONSTRAINT FK_ProductionLog_WO      FOREIGN KEY  (WorkOrderId) REFERENCES WorkOrder(WorkOrderId)
        ON DELETE CASCADE,
    CONSTRAINT FK_ProductionLog_Line    FOREIGN KEY  (LineId)      REFERENCES Line(LineId),
    CONSTRAINT FK_ProductionLog_Shift   FOREIGN KEY  (ShiftId)     REFERENCES Shift(ShiftId),
    CONSTRAINT CK_ProductionLog_Event   CHECK (EventType IN (
        'Start','Stop','Pause','Resume','Output','Scrap','QCPass','QCFail','Alarm','Note'
    ))
);

CREATE INDEX IX_ProductionLog_WO        ON ProductionLog(WorkOrderId);
CREATE INDEX IX_ProductionLog_LogTime   ON ProductionLog(LogTime);
CREATE INDEX IX_ProductionLog_Serial    ON ProductionLog(SerialNumber);
CREATE INDEX IX_ProductionLog_EventType ON ProductionLog(EventType);

-- ============================================================
-- 7. TRACE HISTORY - Lịch sử truy vết tổng hợp
--    Tổng hợp mối liên hệ: WO <-> NVL <-> Log <-> Sản phẩm
--    Phục vụ truy vết ngược (backward) và xuôi (forward)
-- ============================================================
CREATE TABLE TraceHistory (
    TraceId             INT             NOT NULL IDENTITY(1,1),
    WorkOrderId         INT             NOT NULL,
    ProductionLogId     INT             NULL,      -- Log cụ thể liên quan
    MaterialInputId     INT             NULL,      -- NVL liên quan (nếu có)

    -- Thông tin sản phẩm đầu ra
    SerialNumber        NVARCHAR(200)   NULL,
    LotNumber           NVARCHAR(100)   NULL,      -- Lô sản phẩm thành phẩm

    -- Thông tin NVL (denormalized để truy vết nhanh)
    MaterialCode        NVARCHAR(100)   NULL,
    MaterialLotNumber   NVARCHAR(100)   NULL,

    TraceType           NVARCHAR(50)    NOT NULL,
    -- Produced | Scrapped | MaterialConsumed | QCPassed | QCFailed | Reworked

    OccurredAt          DATETIME2       NOT NULL DEFAULT GETDATE(),
    OperatorId          NVARCHAR(100)   NULL,
    StationCode         NVARCHAR(100)   NULL,
    Remark              NVARCHAR(MAX)   NULL,
    CreatedAt           DATETIME2       NOT NULL DEFAULT GETDATE(),

    CONSTRAINT PK_TraceHistory              PRIMARY KEY  (TraceId),
    CONSTRAINT FK_TraceHistory_WO           FOREIGN KEY  (WorkOrderId)    REFERENCES WorkOrder(WorkOrderId),
    CONSTRAINT FK_TraceHistory_ProdLog      FOREIGN KEY  (ProductionLogId) REFERENCES ProductionLog(ProductionLogId),
    CONSTRAINT FK_TraceHistory_Material     FOREIGN KEY  (MaterialInputId) REFERENCES MaterialInput(MaterialInputId),
    CONSTRAINT CK_TraceHistory_TraceType    CHECK (TraceType IN (
        'Produced','Scrapped','MaterialConsumed','QCPassed','QCFailed','Reworked'
    ))
);

CREATE INDEX IX_TraceHistory_WO             ON TraceHistory(WorkOrderId);
CREATE INDEX IX_TraceHistory_SerialNo       ON TraceHistory(SerialNumber);
CREATE INDEX IX_TraceHistory_LotNo          ON TraceHistory(LotNumber);
CREATE INDEX IX_TraceHistory_MaterialLot    ON TraceHistory(MaterialLotNumber);
CREATE INDEX IX_TraceHistory_OccurredAt     ON TraceHistory(OccurredAt);

-- ============================================================
-- VIEWS tiện ích cho Traceability
-- ============================================================

-- Truy vết xuôi: từ lô NVL → sản phẩm đầu ra
CREATE OR ALTER VIEW vw_ForwardTrace AS
SELECT
    mi.LotNumber            AS MaterialLotNumber,
    mi.MaterialCode,
    mi.MaterialName,
    wo.WONumber,
    wo.PlannedStartAt,
    wo.ActualStartAt,
    wo.ActualEndAt,
    p.ProductCode,
    p.ProductName,
    l.LineCode,
    l.LineName,
    th.SerialNumber         AS OutputSerialNumber,
    th.LotNumber            AS OutputLotNumber,
    th.TraceType,
    th.OccurredAt
FROM TraceHistory th
INNER JOIN WorkOrder         wo  ON wo.WorkOrderId     = th.WorkOrderId
INNER JOIN Product           p   ON p.ProductId        = wo.ProductId
INNER JOIN Line              l   ON l.LineId           = wo.LineId
LEFT  JOIN MaterialInput     mi  ON mi.MaterialInputId = th.MaterialInputId;

-- Truy vết ngược: từ SerialNumber/Lô thành phẩm → NVL gốc
CREATE OR ALTER VIEW vw_BackwardTrace AS
SELECT
    th.SerialNumber,
    th.LotNumber            AS OutputLotNumber,
    wo.WONumber,
    p.ProductCode,
    p.ProductName,
    mi.MaterialCode,
    mi.MaterialName,
    mi.LotNumber            AS MaterialLotNumber,
    mi.BatchNumber,
    mi.Supplier,
    mi.InputAt,
    l.LineCode,
    l.LineName,
    th.OccurredAt
FROM TraceHistory th
INNER JOIN WorkOrder         wo  ON wo.WorkOrderId     = th.WorkOrderId
INNER JOIN Product           p   ON p.ProductId        = wo.ProductId
INNER JOIN Line              l   ON l.LineId           = wo.LineId
LEFT  JOIN MaterialInput     mi  ON mi.MaterialInputId = th.MaterialInputId;

-- ============================================================
-- SAMPLE DATA (tuỳ chọn - xoá nếu không cần)
-- ============================================================

INSERT INTO Line   (LineCode, LineName, Location) VALUES
    ('L01', 'Dây chuyền 1 - SMT',  'Nhà T1'),
    ('L02', 'Dây chuyền 2 - THT',  'Nhà T1'),
    ('L03', 'Dây chuyền 3 - Final','Nhà T2');

INSERT INTO Shift  (ShiftCode, ShiftName, StartTime, EndTime, IsOvernight) VALUES
    ('S1', 'Ca Sáng',   '06:00', '14:00', 0),
    ('S2', 'Ca Chiều',  '14:00', '22:00', 0),
    ('S3', 'Ca Đêm',    '22:00', '06:00', 1);

INSERT INTO Product (ProductCode, ProductName, Category, Unit, StandardCycleTime) VALUES
    ('P-001', 'Main Board Rev.C',  'PCB', 'PCS', 45.5),
    ('P-002', 'Power Module 24V',  'PSU', 'PCS', 30.0),
    ('P-003', 'HMI Panel 7inch',   'HMI', 'PCS', 60.0);

INSERT INTO WorkOrder (WONumber, ProductId, LineId, ShiftId, PlannedQty, Status, PlannedStartAt, PlannedEndAt) VALUES
    ('WO-2026-001', 1, 1, 1, 500, 'Released',   '2026-03-03 06:00', '2026-03-03 14:00'),
    ('WO-2026-002', 2, 2, 2, 300, 'Planned',    '2026-03-04 14:00', '2026-03-04 22:00'),
    ('WO-2026-003', 3, 3, 3, 200, 'InProgress', '2026-03-02 22:00', '2026-03-03 06:00');
