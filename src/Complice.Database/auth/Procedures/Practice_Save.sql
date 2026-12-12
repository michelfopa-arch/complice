-- Starts the user's accountant practice (roadmap #24), or renames it. Returns the PracticeId.
-- Errors: 50023 NAME_REQUIRED.
CREATE PROCEDURE [auth].[Practice_Save]
    @UserId INT,
    @Name   NVARCHAR(200)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET @Name = LTRIM(RTRIM(@Name));
    IF @Name IS NULL OR @Name = N''
        THROW 50023, N'NAME_REQUIRED', 1;
    BEGIN TRANSACTION;
    UPDATE [auth].[Practice] WITH (UPDLOCK, HOLDLOCK) SET [Name] = @Name WHERE [OwnerUserId] = @UserId;
    IF @@ROWCOUNT = 0
        INSERT INTO [auth].[Practice] ([OwnerUserId], [Name]) VALUES (@UserId, @Name);
    COMMIT TRANSACTION;
    SELECT [PracticeId] FROM [auth].[Practice] WHERE [OwnerUserId] = @UserId;
END;
