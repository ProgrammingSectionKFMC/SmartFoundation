CREATE TABLE [Tickets].[TicketCoAssignee] (
    [ticketCoAssigneeID]     BIGINT         IDENTITY (1, 1) NOT NULL,
    [ticketID_FK]            BIGINT         NOT NULL,
    [idaraID_FK]             INT            NOT NULL,
    [userID_FK]              INT            NOT NULL,
    [ticketCoAssigneeActive] BIT            CONSTRAINT [DF_Tickets_TicketCoAssignee_active] DEFAULT ((1)) NOT NULL,
    [entryDate]              DATETIME       CONSTRAINT [DF_Tickets_TicketCoAssignee_entryDate] DEFAULT (getdate()) NULL,
    [entryData]              NVARCHAR (20)  NULL,
    [hostName]               NVARCHAR (200) NULL,
    CONSTRAINT [PK_Tickets_TicketCoAssignee] PRIMARY KEY CLUSTERED ([ticketCoAssigneeID] ASC)
);


GO

CREATE NONCLUSTERED INDEX [IX_Tickets_TicketCoAssignee_ticket]
    ON [Tickets].[TicketCoAssignee]([ticketID_FK] ASC)
    INCLUDE([userID_FK], [ticketCoAssigneeActive]);


GO
