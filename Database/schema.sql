-- Roshetta - database schema (SQL Server)
-- Generated from the EF Core migration of Rosetta.DAL. Creates all tables, keys, foreign keys and indexes.
-- Note: use either this script OR "Update-Database", not both on the same database.

IF DB_ID(N'RoshettaDB') IS NULL CREATE DATABASE [RoshettaDB];
GO
USE [RoshettaDB];
GO

CREATE TABLE [APP_ROLE] (
    [RoleId] int IDENTITY(1,1) NOT NULL,
    [Name] nvarchar(100) NOT NULL,
    CONSTRAINT [PK_APP_ROLE] PRIMARY KEY ([RoleId])
);
GO

CREATE TABLE [APP_USER] (
    [UserId] int IDENTITY(1,1) NOT NULL,
    [FullName] nvarchar(200) NOT NULL,
    [Email] nvarchar(255) NOT NULL,
    [Phone] nvarchar(50) NULL,
    [PreferredLanguage] nvarchar(10) NULL,
    [TimeZone] nvarchar(100) NULL,
    [IsActive] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_APP_USER] PRIMARY KEY ([UserId])
);
GO

CREATE TABLE [INGREDIENT] (
    [IngredientId] int IDENTITY(1,1) NOT NULL,
    [NameEn] nvarchar(255) NOT NULL,
    [NameAr] nvarchar(255) NOT NULL,
    CONSTRAINT [PK_INGREDIENT] PRIMARY KEY ([IngredientId])
);
GO

CREATE TABLE [PHARMACY] (
    [PharmacyId] int IDENTITY(1,1) NOT NULL,
    [Name] nvarchar(255) NOT NULL,
    [LicenseNumber] nvarchar(100) NOT NULL,
    [Phone] nvarchar(50) NULL,
    [AddressText] nvarchar(500) NULL,
    [IsActive] bit NOT NULL,
    CONSTRAINT [PK_PHARMACY] PRIMARY KEY ([PharmacyId])
);
GO

CREATE TABLE [ADDRESS] (
    [AddressId] int IDENTITY(1,1) NOT NULL,
    [UserId] int NOT NULL,
    [Governorate] nvarchar(100) NULL,
    [City] nvarchar(100) NULL,
    [Street] nvarchar(255) NULL,
    [Building] nvarchar(100) NULL,
    [IsDefault] bit NOT NULL,
    CONSTRAINT [PK_ADDRESS] PRIMARY KEY ([AddressId]),
    CONSTRAINT [FK_ADDRESS_APP_USER_UserId] FOREIGN KEY ([UserId]) REFERENCES [APP_USER] ([UserId]) ON DELETE CASCADE
);
GO

CREATE TABLE [AUDIT_LOG] (
    [AuditLogId] int IDENTITY(1,1) NOT NULL,
    [ActorUserId] int NOT NULL,
    [Action] nvarchar(100) NOT NULL,
    [EntityType] nvarchar(100) NOT NULL,
    [EntityId] int NOT NULL,
    [OccurredAt] datetime2 NOT NULL,
    CONSTRAINT [PK_AUDIT_LOG] PRIMARY KEY ([AuditLogId]),
    CONSTRAINT [FK_AUDIT_LOG_APP_USER_ActorUserId] FOREIGN KEY ([ActorUserId]) REFERENCES [APP_USER] ([UserId])
);
GO

CREATE TABLE [CONSENT_RECORD] (
    [ConsentId] int IDENTITY(1,1) NOT NULL,
    [UserId] int NOT NULL,
    [Purpose] nvarchar(500) NOT NULL,
    [IsGranted] bit NOT NULL,
    [PolicyVersion] nvarchar(50) NULL,
    [GrantedAt] datetime2 NULL,
    [WithdrawnAt] datetime2 NULL,
    CONSTRAINT [PK_CONSENT_RECORD] PRIMARY KEY ([ConsentId]),
    CONSTRAINT [FK_CONSENT_RECORD_APP_USER_UserId] FOREIGN KEY ([UserId]) REFERENCES [APP_USER] ([UserId])
);
GO

CREATE TABLE [CONVERSATION] (
    [ConversationId] int IDENTITY(1,1) NOT NULL,
    [UserId] int NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [Status] nvarchar(50) NOT NULL,
    CONSTRAINT [PK_CONVERSATION] PRIMARY KEY ([ConversationId]),
    CONSTRAINT [FK_CONVERSATION_APP_USER_UserId] FOREIGN KEY ([UserId]) REFERENCES [APP_USER] ([UserId])
);
GO

CREATE TABLE [INTERACTION_RULESET] (
    [RuleSetId] int IDENTITY(1,1) NOT NULL,
    [Version] nvarchar(50) NOT NULL,
    [Status] nvarchar(50) NOT NULL,
    [ApprovedByUserId] int NULL,
    [ApprovedAt] datetime2 NULL,
    CONSTRAINT [PK_INTERACTION_RULESET] PRIMARY KEY ([RuleSetId]),
    CONSTRAINT [FK_INTERACTION_RULESET_APP_USER_ApprovedByUserId] FOREIGN KEY ([ApprovedByUserId]) REFERENCES [APP_USER] ([UserId]) ON DELETE SET NULL
);
GO

CREATE TABLE [KB_DOCUMENT] (
    [DocumentId] int IDENTITY(1,1) NOT NULL,
    [Title] nvarchar(500) NOT NULL,
    [SourceName] nvarchar(255) NULL,
    [SourceUrl] nvarchar(1000) NULL,
    [Language] nvarchar(10) NULL,
    [Version] nvarchar(50) NULL,
    [ReviewStatus] nvarchar(50) NULL,
    [ReviewedByUserId] int NULL,
    [ReviewedAt] datetime2 NULL,
    [PublishedAt] datetime2 NULL,
    CONSTRAINT [PK_KB_DOCUMENT] PRIMARY KEY ([DocumentId]),
    CONSTRAINT [FK_KB_DOCUMENT_APP_USER_ReviewedByUserId] FOREIGN KEY ([ReviewedByUserId]) REFERENCES [APP_USER] ([UserId]) ON DELETE SET NULL
);
GO

CREATE TABLE [MEDICATION_PLAN] (
    [PlanId] int IDENTITY(1,1) NOT NULL,
    [UserId] int NOT NULL,
    [PlanName] nvarchar(255) NOT NULL,
    [StartDate] datetime2 NOT NULL,
    [EndDate] datetime2 NULL,
    [Status] nvarchar(50) NOT NULL,
    [TimeZone] nvarchar(100) NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_MEDICATION_PLAN] PRIMARY KEY ([PlanId]),
    CONSTRAINT [FK_MEDICATION_PLAN_APP_USER_UserId] FOREIGN KEY ([UserId]) REFERENCES [APP_USER] ([UserId])
);
GO

CREATE TABLE [MEDICINE] (
    [MedicineId] int IDENTITY(1,1) NOT NULL,
    [NameEn] nvarchar(255) NOT NULL,
    [NameAr] nvarchar(255) NOT NULL,
    [IntendedUse] nvarchar(500) NULL,
    [SideEffects] nvarchar(max) NULL,
    [Warnings] nvarchar(max) NULL,
    [PrescriptionType] nvarchar(50) NULL,
    [ContentStatus] nvarchar(50) NULL,
    [ContentVersion] nvarchar(50) NULL,
    [ReviewedByUserId] int NULL,
    [ReviewedAt] datetime2 NULL,
    CONSTRAINT [PK_MEDICINE] PRIMARY KEY ([MedicineId]),
    CONSTRAINT [FK_MEDICINE_APP_USER_ReviewedByUserId] FOREIGN KEY ([ReviewedByUserId]) REFERENCES [APP_USER] ([UserId]) ON DELETE SET NULL
);
GO

CREATE TABLE [USER_ROLE] (
    [UserId] int NOT NULL,
    [RoleId] int NOT NULL,
    CONSTRAINT [PK_USER_ROLE] PRIMARY KEY ([UserId], [RoleId]),
    CONSTRAINT [FK_USER_ROLE_APP_ROLE_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [APP_ROLE] ([RoleId]) ON DELETE CASCADE,
    CONSTRAINT [FK_USER_ROLE_APP_USER_UserId] FOREIGN KEY ([UserId]) REFERENCES [APP_USER] ([UserId]) ON DELETE CASCADE
);
GO

CREATE TABLE [CART] (
    [CartId] int IDENTITY(1,1) NOT NULL,
    [UserId] int NOT NULL,
    [PharmacyId] int NOT NULL,
    [Status] nvarchar(50) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_CART] PRIMARY KEY ([CartId]),
    CONSTRAINT [FK_CART_APP_USER_UserId] FOREIGN KEY ([UserId]) REFERENCES [APP_USER] ([UserId]),
    CONSTRAINT [FK_CART_PHARMACY_PharmacyId] FOREIGN KEY ([PharmacyId]) REFERENCES [PHARMACY] ([PharmacyId])
);
GO

CREATE TABLE [CUSTOMER_ORDER] (
    [OrderId] int IDENTITY(1,1) NOT NULL,
    [OrderNumber] nvarchar(100) NOT NULL,
    [CustomerUserId] int NOT NULL,
    [PharmacyId] int NOT NULL,
    [Status] nvarchar(50) NOT NULL,
    [RxReviewStatus] nvarchar(50) NULL,
    [ReviewedByUserId] int NULL,
    [TotalAmount] decimal(18,2) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_CUSTOMER_ORDER] PRIMARY KEY ([OrderId]),
    CONSTRAINT [FK_CUSTOMER_ORDER_APP_USER_CustomerUserId] FOREIGN KEY ([CustomerUserId]) REFERENCES [APP_USER] ([UserId]),
    CONSTRAINT [FK_CUSTOMER_ORDER_APP_USER_ReviewedByUserId] FOREIGN KEY ([ReviewedByUserId]) REFERENCES [APP_USER] ([UserId]) ON DELETE SET NULL,
    CONSTRAINT [FK_CUSTOMER_ORDER_PHARMACY_PharmacyId] FOREIGN KEY ([PharmacyId]) REFERENCES [PHARMACY] ([PharmacyId])
);
GO

CREATE TABLE [PHARMACY_STAFF] (
    [PharmacyId] int NOT NULL,
    [UserId] int NOT NULL,
    [StaffRole] nvarchar(100) NULL,
    [IsActive] bit NOT NULL,
    CONSTRAINT [PK_PHARMACY_STAFF] PRIMARY KEY ([PharmacyId], [UserId]),
    CONSTRAINT [FK_PHARMACY_STAFF_APP_USER_UserId] FOREIGN KEY ([UserId]) REFERENCES [APP_USER] ([UserId]) ON DELETE CASCADE,
    CONSTRAINT [FK_PHARMACY_STAFF_PHARMACY_PharmacyId] FOREIGN KEY ([PharmacyId]) REFERENCES [PHARMACY] ([PharmacyId]) ON DELETE CASCADE
);
GO

CREATE TABLE [MESSAGE] (
    [MessageId] int IDENTITY(1,1) NOT NULL,
    [ConversationId] int NOT NULL,
    [SenderType] nvarchar(50) NOT NULL,
    [Content] nvarchar(max) NOT NULL,
    [SafetyStatus] nvarchar(50) NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_MESSAGE] PRIMARY KEY ([MessageId]),
    CONSTRAINT [FK_MESSAGE_CONVERSATION_ConversationId] FOREIGN KEY ([ConversationId]) REFERENCES [CONVERSATION] ([ConversationId])
);
GO

CREATE TABLE [INTERACTION] (
    [InteractionId] int IDENTITY(1,1) NOT NULL,
    [RuleSetId] int NOT NULL,
    [IngredientAId] int NOT NULL,
    [IngredientBId] int NOT NULL,
    [Severity] nvarchar(50) NULL,
    [ClinicalEffect] nvarchar(max) NULL,
    [RecommendedAction] nvarchar(max) NULL,
    [SourceReference] nvarchar(500) NULL,
    CONSTRAINT [PK_INTERACTION] PRIMARY KEY ([InteractionId]),
    CONSTRAINT [FK_INTERACTION_INGREDIENT_IngredientAId] FOREIGN KEY ([IngredientAId]) REFERENCES [INGREDIENT] ([IngredientId]),
    CONSTRAINT [FK_INTERACTION_INGREDIENT_IngredientBId] FOREIGN KEY ([IngredientBId]) REFERENCES [INGREDIENT] ([IngredientId]),
    CONSTRAINT [FK_INTERACTION_INTERACTION_RULESET_RuleSetId] FOREIGN KEY ([RuleSetId]) REFERENCES [INTERACTION_RULESET] ([RuleSetId])
);
GO

CREATE TABLE [INTERACTION_CHECK] (
    [InteractionCheckId] int IDENTITY(1,1) NOT NULL,
    [UserId] int NOT NULL,
    [RuleSetId] int NOT NULL,
    [ConsentId] int NULL,
    [CheckedAt] datetime2 NOT NULL,
    [ResultSummary] nvarchar(max) NULL,
    CONSTRAINT [PK_INTERACTION_CHECK] PRIMARY KEY ([InteractionCheckId]),
    CONSTRAINT [FK_INTERACTION_CHECK_APP_USER_UserId] FOREIGN KEY ([UserId]) REFERENCES [APP_USER] ([UserId]),
    CONSTRAINT [FK_INTERACTION_CHECK_CONSENT_RECORD_ConsentId] FOREIGN KEY ([ConsentId]) REFERENCES [CONSENT_RECORD] ([ConsentId]) ON DELETE SET NULL,
    CONSTRAINT [FK_INTERACTION_CHECK_INTERACTION_RULESET_RuleSetId] FOREIGN KEY ([RuleSetId]) REFERENCES [INTERACTION_RULESET] ([RuleSetId])
);
GO

CREATE TABLE [KB_CHUNK] (
    [ChunkId] int IDENTITY(1,1) NOT NULL,
    [DocumentId] int NOT NULL,
    [ChunkIndex] int NOT NULL,
    [Content] nvarchar(max) NOT NULL,
    [EmbeddingReference] nvarchar(500) NULL,
    CONSTRAINT [PK_KB_CHUNK] PRIMARY KEY ([ChunkId]),
    CONSTRAINT [FK_KB_CHUNK_KB_DOCUMENT_DocumentId] FOREIGN KEY ([DocumentId]) REFERENCES [KB_DOCUMENT] ([DocumentId])
);
GO

CREATE TABLE [MEDICINE_INGREDIENT] (
    [MedicineId] int NOT NULL,
    [IngredientId] int NOT NULL,
    [IngredientStrength] nvarchar(100) NULL,
    CONSTRAINT [PK_MEDICINE_INGREDIENT] PRIMARY KEY ([MedicineId], [IngredientId]),
    CONSTRAINT [FK_MEDICINE_INGREDIENT_INGREDIENT_IngredientId] FOREIGN KEY ([IngredientId]) REFERENCES [INGREDIENT] ([IngredientId]) ON DELETE CASCADE,
    CONSTRAINT [FK_MEDICINE_INGREDIENT_MEDICINE_MedicineId] FOREIGN KEY ([MedicineId]) REFERENCES [MEDICINE] ([MedicineId]) ON DELETE CASCADE
);
GO

CREATE TABLE [PRODUCT] (
    [ProductId] int IDENTITY(1,1) NOT NULL,
    [MedicineId] int NOT NULL,
    [BrandNameEn] nvarchar(255) NULL,
    [BrandNameAr] nvarchar(255) NULL,
    [Strength] nvarchar(100) NULL,
    [DosageForm] nvarchar(100) NULL,
    [PackSize] nvarchar(100) NULL,
    [SKU] nvarchar(100) NULL,
    [IsActive] bit NOT NULL,
    CONSTRAINT [PK_PRODUCT] PRIMARY KEY ([ProductId]),
    CONSTRAINT [FK_PRODUCT_MEDICINE_MedicineId] FOREIGN KEY ([MedicineId]) REFERENCES [MEDICINE] ([MedicineId])
);
GO

CREATE TABLE [ORDER_STATUS_HISTORY] (
    [StatusHistoryId] int IDENTITY(1,1) NOT NULL,
    [OrderId] int NOT NULL,
    [ChangedByUserId] int NOT NULL,
    [Status] nvarchar(50) NOT NULL,
    [Notes] nvarchar(max) NULL,
    [ChangedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_ORDER_STATUS_HISTORY] PRIMARY KEY ([StatusHistoryId]),
    CONSTRAINT [FK_ORDER_STATUS_HISTORY_APP_USER_ChangedByUserId] FOREIGN KEY ([ChangedByUserId]) REFERENCES [APP_USER] ([UserId]),
    CONSTRAINT [FK_ORDER_STATUS_HISTORY_CUSTOMER_ORDER_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [CUSTOMER_ORDER] ([OrderId]) ON DELETE CASCADE
);
GO

CREATE TABLE [PAYMENT] (
    [PaymentId] int IDENTITY(1,1) NOT NULL,
    [OrderId] int NOT NULL,
    [Method] nvarchar(50) NOT NULL,
    [Amount] decimal(18,2) NOT NULL,
    [Status] nvarchar(50) NOT NULL,
    [PaidAt] datetime2 NULL,
    CONSTRAINT [PK_PAYMENT] PRIMARY KEY ([PaymentId]),
    CONSTRAINT [FK_PAYMENT_CUSTOMER_ORDER_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [CUSTOMER_ORDER] ([OrderId]) ON DELETE CASCADE
);
GO

CREATE TABLE [RX_UPLOAD] (
    [RxUploadId] int IDENTITY(1,1) NOT NULL,
    [OrderId] int NOT NULL,
    [UploadedByUserId] int NOT NULL,
    [FileReference] nvarchar(500) NOT NULL,
    [ReviewStatus] nvarchar(50) NULL,
    [UploadedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_RX_UPLOAD] PRIMARY KEY ([RxUploadId]),
    CONSTRAINT [FK_RX_UPLOAD_APP_USER_UploadedByUserId] FOREIGN KEY ([UploadedByUserId]) REFERENCES [APP_USER] ([UserId]),
    CONSTRAINT [FK_RX_UPLOAD_CUSTOMER_ORDER_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [CUSTOMER_ORDER] ([OrderId]) ON DELETE CASCADE
);
GO

CREATE TABLE [MESSAGE_FEEDBACK] (
    [FeedbackId] int IDENTITY(1,1) NOT NULL,
    [MessageId] int NOT NULL,
    [UserId] int NOT NULL,
    [Rating] int NULL,
    [Comment] nvarchar(max) NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_MESSAGE_FEEDBACK] PRIMARY KEY ([FeedbackId]),
    CONSTRAINT [FK_MESSAGE_FEEDBACK_APP_USER_UserId] FOREIGN KEY ([UserId]) REFERENCES [APP_USER] ([UserId]),
    CONSTRAINT [FK_MESSAGE_FEEDBACK_MESSAGE_MessageId] FOREIGN KEY ([MessageId]) REFERENCES [MESSAGE] ([MessageId])
);
GO

CREATE TABLE [SAFETY_FLAG] (
    [SafetyFlagId] int IDENTITY(1,1) NOT NULL,
    [UserId] int NOT NULL,
    [ConversationId] int NOT NULL,
    [MessageId] int NOT NULL,
    [InteractionCheckId] int NULL,
    [FlagType] nvarchar(100) NOT NULL,
    [Severity] nvarchar(50) NULL,
    [Reason] nvarchar(max) NULL,
    [Status] nvarchar(50) NOT NULL,
    [ReviewedByUserId] int NULL,
    [CreatedAt] datetime2 NOT NULL,
    [ReviewedAt] datetime2 NULL,
    CONSTRAINT [PK_SAFETY_FLAG] PRIMARY KEY ([SafetyFlagId]),
    CONSTRAINT [FK_SAFETY_FLAG_APP_USER_ReviewedByUserId] FOREIGN KEY ([ReviewedByUserId]) REFERENCES [APP_USER] ([UserId]) ON DELETE SET NULL,
    CONSTRAINT [FK_SAFETY_FLAG_APP_USER_UserId] FOREIGN KEY ([UserId]) REFERENCES [APP_USER] ([UserId]),
    CONSTRAINT [FK_SAFETY_FLAG_CONVERSATION_ConversationId] FOREIGN KEY ([ConversationId]) REFERENCES [CONVERSATION] ([ConversationId]),
    CONSTRAINT [FK_SAFETY_FLAG_INTERACTION_CHECK_InteractionCheckId] FOREIGN KEY ([InteractionCheckId]) REFERENCES [INTERACTION_CHECK] ([InteractionCheckId]) ON DELETE SET NULL,
    CONSTRAINT [FK_SAFETY_FLAG_MESSAGE_MessageId] FOREIGN KEY ([MessageId]) REFERENCES [MESSAGE] ([MessageId])
);
GO

CREATE TABLE [MESSAGE_CITATION] (
    [MessageId] int NOT NULL,
    [ChunkId] int NOT NULL,
    [CitationOrder] int NOT NULL,
    CONSTRAINT [PK_MESSAGE_CITATION] PRIMARY KEY ([MessageId], [ChunkId]),
    CONSTRAINT [FK_MESSAGE_CITATION_KB_CHUNK_ChunkId] FOREIGN KEY ([ChunkId]) REFERENCES [KB_CHUNK] ([ChunkId]),
    CONSTRAINT [FK_MESSAGE_CITATION_MESSAGE_MessageId] FOREIGN KEY ([MessageId]) REFERENCES [MESSAGE] ([MessageId])
);
GO

CREATE TABLE [INVENTORY] (
    [InventoryId] int IDENTITY(1,1) NOT NULL,
    [PharmacyId] int NOT NULL,
    [ProductId] int NOT NULL,
    [StockQuantity] int NOT NULL,
    [UnitPrice] decimal(18,2) NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_INVENTORY] PRIMARY KEY ([InventoryId]),
    CONSTRAINT [FK_INVENTORY_PHARMACY_PharmacyId] FOREIGN KEY ([PharmacyId]) REFERENCES [PHARMACY] ([PharmacyId]),
    CONSTRAINT [FK_INVENTORY_PRODUCT_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [PRODUCT] ([ProductId])
);
GO

CREATE TABLE [PLAN_ITEM] (
    [PlanItemId] int IDENTITY(1,1) NOT NULL,
    [PlanId] int NOT NULL,
    [MedicineId] int NOT NULL,
    [ProductId] int NULL,
    [MedicineNameEntered] nvarchar(255) NULL,
    [DoseAmount] decimal(18,4) NULL,
    [DoseUnit] nvarchar(50) NULL,
    [Instructions] nvarchar(max) NULL,
    [SupplyRemaining] decimal(18,2) NULL,
    [RefillThreshold] decimal(18,2) NULL,
    [IsActive] bit NOT NULL,
    CONSTRAINT [PK_PLAN_ITEM] PRIMARY KEY ([PlanItemId]),
    CONSTRAINT [FK_PLAN_ITEM_MEDICATION_PLAN_PlanId] FOREIGN KEY ([PlanId]) REFERENCES [MEDICATION_PLAN] ([PlanId]) ON DELETE CASCADE,
    CONSTRAINT [FK_PLAN_ITEM_MEDICINE_MedicineId] FOREIGN KEY ([MedicineId]) REFERENCES [MEDICINE] ([MedicineId]),
    CONSTRAINT [FK_PLAN_ITEM_PRODUCT_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [PRODUCT] ([ProductId])
);
GO

CREATE TABLE [CART_ITEM] (
    [CartItemId] int IDENTITY(1,1) NOT NULL,
    [CartId] int NOT NULL,
    [InventoryId] int NOT NULL,
    [Quantity] int NOT NULL,
    CONSTRAINT [PK_CART_ITEM] PRIMARY KEY ([CartItemId]),
    CONSTRAINT [FK_CART_ITEM_CART_CartId] FOREIGN KEY ([CartId]) REFERENCES [CART] ([CartId]) ON DELETE CASCADE,
    CONSTRAINT [FK_CART_ITEM_INVENTORY_InventoryId] FOREIGN KEY ([InventoryId]) REFERENCES [INVENTORY] ([InventoryId])
);
GO

CREATE TABLE [ORDER_ITEM] (
    [OrderItemId] int IDENTITY(1,1) NOT NULL,
    [OrderId] int NOT NULL,
    [InventoryId] int NOT NULL,
    [Quantity] int NOT NULL,
    [UnitPriceSnapshot] decimal(18,2) NOT NULL,
    [ProductNameSnapshot] nvarchar(255) NULL,
    [LineTotal] decimal(18,2) NOT NULL,
    CONSTRAINT [PK_ORDER_ITEM] PRIMARY KEY ([OrderItemId]),
    CONSTRAINT [FK_ORDER_ITEM_CUSTOMER_ORDER_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [CUSTOMER_ORDER] ([OrderId]) ON DELETE CASCADE,
    CONSTRAINT [FK_ORDER_ITEM_INVENTORY_InventoryId] FOREIGN KEY ([InventoryId]) REFERENCES [INVENTORY] ([InventoryId])
);
GO

CREATE TABLE [INTERACTION_CHECK_ITEM] (
    [CheckItemId] int IDENTITY(1,1) NOT NULL,
    [InteractionCheckId] int NOT NULL,
    [PlanItemId] int NOT NULL,
    [MedicineId] int NOT NULL,
    [EnteredName] nvarchar(255) NULL,
    CONSTRAINT [PK_INTERACTION_CHECK_ITEM] PRIMARY KEY ([CheckItemId]),
    CONSTRAINT [FK_INTERACTION_CHECK_ITEM_INTERACTION_CHECK_InteractionCheckId] FOREIGN KEY ([InteractionCheckId]) REFERENCES [INTERACTION_CHECK] ([InteractionCheckId]),
    CONSTRAINT [FK_INTERACTION_CHECK_ITEM_MEDICINE_MedicineId] FOREIGN KEY ([MedicineId]) REFERENCES [MEDICINE] ([MedicineId]),
    CONSTRAINT [FK_INTERACTION_CHECK_ITEM_PLAN_ITEM_PlanItemId] FOREIGN KEY ([PlanItemId]) REFERENCES [PLAN_ITEM] ([PlanItemId])
);
GO

CREATE TABLE [MEDICATION_SCHEDULE] (
    [ScheduleId] int IDENTITY(1,1) NOT NULL,
    [PlanItemId] int NOT NULL,
    [ScheduleType] nvarchar(50) NOT NULL,
    [IntervalHours] int NULL,
    [StartDate] datetime2 NOT NULL,
    [EndDate] datetime2 NULL,
    [IsActive] bit NOT NULL,
    CONSTRAINT [PK_MEDICATION_SCHEDULE] PRIMARY KEY ([ScheduleId]),
    CONSTRAINT [FK_MEDICATION_SCHEDULE_PLAN_ITEM_PlanItemId] FOREIGN KEY ([PlanItemId]) REFERENCES [PLAN_ITEM] ([PlanItemId])
);
GO

CREATE TABLE [REFILL_ALERT] (
    [RefillAlertId] int IDENTITY(1,1) NOT NULL,
    [PlanItemId] int NOT NULL,
    [TriggeredAt] datetime2 NOT NULL,
    [ThresholdAtTrigger] decimal(18,2) NULL,
    [Status] nvarchar(50) NOT NULL,
    CONSTRAINT [PK_REFILL_ALERT] PRIMARY KEY ([RefillAlertId]),
    CONSTRAINT [FK_REFILL_ALERT_PLAN_ITEM_PlanItemId] FOREIGN KEY ([PlanItemId]) REFERENCES [PLAN_ITEM] ([PlanItemId])
);
GO

CREATE TABLE [CHECK_ITEM_INGREDIENT] (
    [CheckItemId] int NOT NULL,
    [IngredientId] int NOT NULL,
    CONSTRAINT [PK_CHECK_ITEM_INGREDIENT] PRIMARY KEY ([CheckItemId], [IngredientId]),
    CONSTRAINT [FK_CHECK_ITEM_INGREDIENT_INGREDIENT_IngredientId] FOREIGN KEY ([IngredientId]) REFERENCES [INGREDIENT] ([IngredientId]) ON DELETE CASCADE,
    CONSTRAINT [FK_CHECK_ITEM_INGREDIENT_INTERACTION_CHECK_ITEM_CheckItemId] FOREIGN KEY ([CheckItemId]) REFERENCES [INTERACTION_CHECK_ITEM] ([CheckItemId]) ON DELETE CASCADE
);
GO

CREATE TABLE [INTERACTION_CHECK_RESULT] (
    [ResultId] int IDENTITY(1,1) NOT NULL,
    [InteractionCheckId] int NOT NULL,
    [InteractionId] int NOT NULL,
    [CheckItemId] int NOT NULL,
    [SeveritySnapshot] nvarchar(50) NULL,
    [ExplanationSnapshot] nvarchar(max) NULL,
    CONSTRAINT [PK_INTERACTION_CHECK_RESULT] PRIMARY KEY ([ResultId]),
    CONSTRAINT [FK_INTERACTION_CHECK_RESULT_INTERACTION_CHECK_ITEM_CheckItemId] FOREIGN KEY ([CheckItemId]) REFERENCES [INTERACTION_CHECK_ITEM] ([CheckItemId]),
    CONSTRAINT [FK_INTERACTION_CHECK_RESULT_INTERACTION_CHECK_InteractionCheckId] FOREIGN KEY ([InteractionCheckId]) REFERENCES [INTERACTION_CHECK] ([InteractionCheckId]),
    CONSTRAINT [FK_INTERACTION_CHECK_RESULT_INTERACTION_InteractionId] FOREIGN KEY ([InteractionId]) REFERENCES [INTERACTION] ([InteractionId])
);
GO

CREATE TABLE [DOSE_EVENT] (
    [DoseEventId] int IDENTITY(1,1) NOT NULL,
    [ScheduleId] int NOT NULL,
    [ScheduledAtUtc] datetime2 NOT NULL,
    [Status] nvarchar(50) NOT NULL,
    [ActionedAtUtc] datetime2 NULL,
    [SnoozedUntilUtc] datetime2 NULL,
    CONSTRAINT [PK_DOSE_EVENT] PRIMARY KEY ([DoseEventId]),
    CONSTRAINT [FK_DOSE_EVENT_MEDICATION_SCHEDULE_ScheduleId] FOREIGN KEY ([ScheduleId]) REFERENCES [MEDICATION_SCHEDULE] ([ScheduleId])
);
GO

CREATE TABLE [SCHEDULE_TIME] (
    [ScheduleTimeId] int IDENTITY(1,1) NOT NULL,
    [ScheduleId] int NOT NULL,
    [LocalTime] time NOT NULL,
    CONSTRAINT [PK_SCHEDULE_TIME] PRIMARY KEY ([ScheduleTimeId]),
    CONSTRAINT [FK_SCHEDULE_TIME_MEDICATION_SCHEDULE_ScheduleId] FOREIGN KEY ([ScheduleId]) REFERENCES [MEDICATION_SCHEDULE] ([ScheduleId]) ON DELETE CASCADE
);
GO

CREATE TABLE [SCHEDULE_WEEKDAY] (
    [ScheduleId] int NOT NULL,
    [DayOfWeek] int NOT NULL,
    CONSTRAINT [PK_SCHEDULE_WEEKDAY] PRIMARY KEY ([ScheduleId], [DayOfWeek]),
    CONSTRAINT [FK_SCHEDULE_WEEKDAY_MEDICATION_SCHEDULE_ScheduleId] FOREIGN KEY ([ScheduleId]) REFERENCES [MEDICATION_SCHEDULE] ([ScheduleId]) ON DELETE CASCADE
);
GO

CREATE TABLE [NOTIFICATION] (
    [NotificationId] int IDENTITY(1,1) NOT NULL,
    [UserId] int NOT NULL,
    [DoseEventId] int NULL,
    [OrderId] int NULL,
    [RefillAlertId] int NULL,
    [NotificationType] nvarchar(100) NOT NULL,
    [Channel] nvarchar(50) NULL,
    [Status] nvarchar(50) NOT NULL,
    [ScheduledAtUtc] datetime2 NULL,
    [SentAtUtc] datetime2 NULL,
    [RetryCount] int NOT NULL,
    CONSTRAINT [PK_NOTIFICATION] PRIMARY KEY ([NotificationId]),
    CONSTRAINT [FK_NOTIFICATION_APP_USER_UserId] FOREIGN KEY ([UserId]) REFERENCES [APP_USER] ([UserId]),
    CONSTRAINT [FK_NOTIFICATION_CUSTOMER_ORDER_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [CUSTOMER_ORDER] ([OrderId]) ON DELETE SET NULL,
    CONSTRAINT [FK_NOTIFICATION_DOSE_EVENT_DoseEventId] FOREIGN KEY ([DoseEventId]) REFERENCES [DOSE_EVENT] ([DoseEventId]) ON DELETE SET NULL,
    CONSTRAINT [FK_NOTIFICATION_REFILL_ALERT_RefillAlertId] FOREIGN KEY ([RefillAlertId]) REFERENCES [REFILL_ALERT] ([RefillAlertId]) ON DELETE SET NULL
);
GO

CREATE INDEX [IX_ADDRESS_UserId] ON [ADDRESS] ([UserId]);
GO
CREATE UNIQUE INDEX [IX_APP_ROLE_Name] ON [APP_ROLE] ([Name]);
GO
CREATE UNIQUE INDEX [IX_APP_USER_Email] ON [APP_USER] ([Email]);
GO
CREATE INDEX [IX_AUDIT_LOG_ActorUserId] ON [AUDIT_LOG] ([ActorUserId]);
GO
CREATE INDEX [IX_CART_PharmacyId] ON [CART] ([PharmacyId]);
GO
CREATE INDEX [IX_CART_UserId] ON [CART] ([UserId]);
GO
CREATE INDEX [IX_CART_ITEM_CartId] ON [CART_ITEM] ([CartId]);
GO
CREATE INDEX [IX_CART_ITEM_InventoryId] ON [CART_ITEM] ([InventoryId]);
GO
CREATE INDEX [IX_CHECK_ITEM_INGREDIENT_IngredientId] ON [CHECK_ITEM_INGREDIENT] ([IngredientId]);
GO
CREATE INDEX [IX_CONSENT_RECORD_UserId] ON [CONSENT_RECORD] ([UserId]);
GO
CREATE INDEX [IX_CONVERSATION_UserId] ON [CONVERSATION] ([UserId]);
GO
CREATE INDEX [IX_CUSTOMER_ORDER_CustomerUserId] ON [CUSTOMER_ORDER] ([CustomerUserId]);
GO
CREATE UNIQUE INDEX [IX_CUSTOMER_ORDER_OrderNumber] ON [CUSTOMER_ORDER] ([OrderNumber]);
GO
CREATE INDEX [IX_CUSTOMER_ORDER_PharmacyId] ON [CUSTOMER_ORDER] ([PharmacyId]);
GO
CREATE INDEX [IX_CUSTOMER_ORDER_ReviewedByUserId] ON [CUSTOMER_ORDER] ([ReviewedByUserId]);
GO
CREATE INDEX [IX_DOSE_EVENT_ScheduleId] ON [DOSE_EVENT] ([ScheduleId]);
GO
CREATE INDEX [IX_INTERACTION_IngredientAId] ON [INTERACTION] ([IngredientAId]);
GO
CREATE INDEX [IX_INTERACTION_IngredientBId] ON [INTERACTION] ([IngredientBId]);
GO
CREATE INDEX [IX_INTERACTION_RuleSetId] ON [INTERACTION] ([RuleSetId]);
GO
CREATE INDEX [IX_INTERACTION_CHECK_ConsentId] ON [INTERACTION_CHECK] ([ConsentId]);
GO
CREATE INDEX [IX_INTERACTION_CHECK_RuleSetId] ON [INTERACTION_CHECK] ([RuleSetId]);
GO
CREATE INDEX [IX_INTERACTION_CHECK_UserId] ON [INTERACTION_CHECK] ([UserId]);
GO
CREATE INDEX [IX_INTERACTION_CHECK_ITEM_InteractionCheckId] ON [INTERACTION_CHECK_ITEM] ([InteractionCheckId]);
GO
CREATE INDEX [IX_INTERACTION_CHECK_ITEM_MedicineId] ON [INTERACTION_CHECK_ITEM] ([MedicineId]);
GO
CREATE INDEX [IX_INTERACTION_CHECK_ITEM_PlanItemId] ON [INTERACTION_CHECK_ITEM] ([PlanItemId]);
GO
CREATE INDEX [IX_INTERACTION_CHECK_RESULT_CheckItemId] ON [INTERACTION_CHECK_RESULT] ([CheckItemId]);
GO
CREATE INDEX [IX_INTERACTION_CHECK_RESULT_InteractionCheckId] ON [INTERACTION_CHECK_RESULT] ([InteractionCheckId]);
GO
CREATE INDEX [IX_INTERACTION_CHECK_RESULT_InteractionId] ON [INTERACTION_CHECK_RESULT] ([InteractionId]);
GO
CREATE INDEX [IX_INTERACTION_RULESET_ApprovedByUserId] ON [INTERACTION_RULESET] ([ApprovedByUserId]);
GO
CREATE INDEX [IX_INVENTORY_PharmacyId] ON [INVENTORY] ([PharmacyId]);
GO
CREATE INDEX [IX_INVENTORY_ProductId] ON [INVENTORY] ([ProductId]);
GO
CREATE INDEX [IX_KB_CHUNK_DocumentId] ON [KB_CHUNK] ([DocumentId]);
GO
CREATE INDEX [IX_KB_DOCUMENT_ReviewedByUserId] ON [KB_DOCUMENT] ([ReviewedByUserId]);
GO
CREATE INDEX [IX_MEDICATION_PLAN_UserId] ON [MEDICATION_PLAN] ([UserId]);
GO
CREATE INDEX [IX_MEDICATION_SCHEDULE_PlanItemId] ON [MEDICATION_SCHEDULE] ([PlanItemId]);
GO
CREATE INDEX [IX_MEDICINE_ReviewedByUserId] ON [MEDICINE] ([ReviewedByUserId]);
GO
CREATE INDEX [IX_MEDICINE_INGREDIENT_IngredientId] ON [MEDICINE_INGREDIENT] ([IngredientId]);
GO
CREATE INDEX [IX_MESSAGE_ConversationId] ON [MESSAGE] ([ConversationId]);
GO
CREATE INDEX [IX_MESSAGE_CITATION_ChunkId] ON [MESSAGE_CITATION] ([ChunkId]);
GO
CREATE INDEX [IX_MESSAGE_FEEDBACK_MessageId] ON [MESSAGE_FEEDBACK] ([MessageId]);
GO
CREATE INDEX [IX_MESSAGE_FEEDBACK_UserId] ON [MESSAGE_FEEDBACK] ([UserId]);
GO
CREATE INDEX [IX_NOTIFICATION_DoseEventId] ON [NOTIFICATION] ([DoseEventId]);
GO
CREATE INDEX [IX_NOTIFICATION_OrderId] ON [NOTIFICATION] ([OrderId]);
GO
CREATE INDEX [IX_NOTIFICATION_RefillAlertId] ON [NOTIFICATION] ([RefillAlertId]);
GO
CREATE INDEX [IX_NOTIFICATION_UserId] ON [NOTIFICATION] ([UserId]);
GO
CREATE INDEX [IX_ORDER_ITEM_InventoryId] ON [ORDER_ITEM] ([InventoryId]);
GO
CREATE INDEX [IX_ORDER_ITEM_OrderId] ON [ORDER_ITEM] ([OrderId]);
GO
CREATE INDEX [IX_ORDER_STATUS_HISTORY_ChangedByUserId] ON [ORDER_STATUS_HISTORY] ([ChangedByUserId]);
GO
CREATE INDEX [IX_ORDER_STATUS_HISTORY_OrderId] ON [ORDER_STATUS_HISTORY] ([OrderId]);
GO
CREATE UNIQUE INDEX [IX_PAYMENT_OrderId] ON [PAYMENT] ([OrderId]);
GO
CREATE UNIQUE INDEX [IX_PHARMACY_LicenseNumber] ON [PHARMACY] ([LicenseNumber]);
GO
CREATE INDEX [IX_PHARMACY_STAFF_UserId] ON [PHARMACY_STAFF] ([UserId]);
GO
CREATE INDEX [IX_PLAN_ITEM_MedicineId] ON [PLAN_ITEM] ([MedicineId]);
GO
CREATE INDEX [IX_PLAN_ITEM_PlanId] ON [PLAN_ITEM] ([PlanId]);
GO
CREATE INDEX [IX_PLAN_ITEM_ProductId] ON [PLAN_ITEM] ([ProductId]);
GO
CREATE INDEX [IX_PRODUCT_MedicineId] ON [PRODUCT] ([MedicineId]);
GO
CREATE UNIQUE INDEX [IX_PRODUCT_SKU] ON [PRODUCT] ([SKU]) WHERE [SKU] IS NOT NULL;
GO
CREATE INDEX [IX_REFILL_ALERT_PlanItemId] ON [REFILL_ALERT] ([PlanItemId]);
GO
CREATE INDEX [IX_RX_UPLOAD_OrderId] ON [RX_UPLOAD] ([OrderId]);
GO
CREATE INDEX [IX_RX_UPLOAD_UploadedByUserId] ON [RX_UPLOAD] ([UploadedByUserId]);
GO
CREATE INDEX [IX_SAFETY_FLAG_ConversationId] ON [SAFETY_FLAG] ([ConversationId]);
GO
CREATE INDEX [IX_SAFETY_FLAG_InteractionCheckId] ON [SAFETY_FLAG] ([InteractionCheckId]);
GO
CREATE INDEX [IX_SAFETY_FLAG_MessageId] ON [SAFETY_FLAG] ([MessageId]);
GO
CREATE INDEX [IX_SAFETY_FLAG_ReviewedByUserId] ON [SAFETY_FLAG] ([ReviewedByUserId]);
GO
CREATE INDEX [IX_SAFETY_FLAG_UserId] ON [SAFETY_FLAG] ([UserId]);
GO
CREATE INDEX [IX_SCHEDULE_TIME_ScheduleId] ON [SCHEDULE_TIME] ([ScheduleId]);
GO
CREATE INDEX [IX_USER_ROLE_RoleId] ON [USER_ROLE] ([RoleId]);
GO
