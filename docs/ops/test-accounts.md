# Test accounts on the live sites

How the owner tries Complice as a customer in both provinces, on complicequebec.ca and compliceontario.ca, without a
personal email address. Decided by the Director on 2026-12-16.

## Why one address per business

Sign-in is one email = one account = one business, with a code sent by email. A test account therefore needs an
address that reaches a real inbox (a made-up address cannot receive the code), and each province needs its own address.

## The addresses

All of them arrive in the one support inbox (support@complicequebec.ca, with support@compliceontario.ca as its second
address) (Microsoft 365 plus addressing: everything after the "+" is
ignored by the mailbox, but Complice treats each one as a different email).

| Use | Address | Site |
|---|---|---|
| Québec test business (owner) | support+test-qc@complicequebec.ca | complicequebec.ca |
| Ontario test business (owner) | support+test-on@compliceontario.ca | compliceontario.ca |
| Test employees, Québec business | support+emp1@complicequebec.ca, support+emp2@complicequebec.ca, ... | signing links by email |
| Test employees, Ontario business | support+emp1@compliceontario.ca, support+emp2@compliceontario.ca, ... | signing links by email |
| Test subcontractors | support+sub1@ the business's province domain, ... | document links by email |

The owner's earlier Ontario account (personal Gmail) can stay as it is, but the two support+test addresses are the
official test businesses: same inbox, same setup, one per province.

## Steps

1. On the province's site, start a free trial with the test address. Read the sign-in code in the support@ inbox.
2. Accept the terms and set up the business as a customer would (use an obviously fake business name, for example
   "Test QC Inc.").
3. Add test employees with the `+emp` addresses and send them policies; open the links from the support@ inbox, ideally
   on a phone.
4. Tell the Director the test businesses exist. The Director keeps their trials open from the admin page
   (`Admin_ExtendTrial`, up to 90 days at a time), so they never expire.

If a sign-in code does not arrive within about 2 minutes, plus addressing may be turned off for the mailbox: tell the
Director, who gives the steps to turn it on in the Microsoft 365 admin center.

The Ontario address works once support@compliceontario.ca is an alias of the support mailbox (owner task "Give the
support mailbox its Ontario address"). The owner's own Microsoft 365 account is for managing the organization only,
never for support or tests.

## Rules

- A test business is not a customer: no payment on it, and leave it out of pilot and market counts.
- Never put real employee names or personal details in a test business.
- A business opened on the other province's site is sent to its own site (province redirect); that is expected.
