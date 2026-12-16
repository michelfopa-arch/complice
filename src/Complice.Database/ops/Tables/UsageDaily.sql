-- How much Complice is used (roadmap #19): one count per day, province, event and detail. No person, business or
-- address is stored, so this needs no consent banner and is kept with no time limit.
-- Events (EventCode, Detail):
--   tool.used             free tool code (holiday_pay, vacation_pay, termination_pay, job_posting, which_rules)
--   quiz.answer           question:option of the public quiz, counted only for subcontractors (roadmap #77)
--   account.created       ''
--   policy.adopted        template code: the business's first adoption of that template
--   policy.updated        template code: a new adoption of a template the business already had
--                         ('own' for a policy the business wrote: adopted when created, updated when saved again;
--                         'own-pdf' for one adopted from an uploaded PDF, roadmap #109)
--   ack.signed            template code, or 'own' for a policy the business wrote (roadmap #40)
--   ack.paper             same detail: a signature on paper recorded by the owner (QA-002)
--   sign.link_done        a per-person signing link with nothing left to sign (roadmap #87): how many were signed
--                         through it, 1 to 8, or 9+
--   remind.staff          an automatic reminder to staff (roadmap #87): '3d' the first, '7d' the second
--   link.renewed          "Ask for a new link" from an expired link (roadmap #87): 'email' (a new link emailed) or
--                         'owners' (no address on file: the owners were told)
--   subscription.started  plan code: Stripe says active or trialing after any other state
--   subscription.canceled plan code
-- The procedures that make these changes count them in the same transaction; tool use is counted by the web app.
CREATE TABLE [ops].[UsageDaily]
(
    [Day]              DATE         NOT NULL,
    [JurisdictionCode] CHAR(2)      NOT NULL,
    [EventCode]        VARCHAR(40)  NOT NULL,
    [Detail]           VARCHAR(60)  NOT NULL CONSTRAINT [DF_UsageDaily_Detail] DEFAULT (''),
    [Count]            INT          NOT NULL,
    CONSTRAINT [PK_UsageDaily] PRIMARY KEY CLUSTERED ([Day], [JurisdictionCode], [EventCode], [Detail])
);
