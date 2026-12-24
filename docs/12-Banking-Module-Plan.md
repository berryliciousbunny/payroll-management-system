# Banking module plan

## Scope

The proposed module would manage customer accounts and an internal transaction ledger. The existing payroll application remains a separate business area. The banking module has no implementation yet.

## Proposed records

| Record | Purpose |
| --- | --- |
| Customer | Customer reference and profile |
| Account | Account number, currency, status and customer relationship |
| Journal entry | One business transaction with a reference, date and description |
| Posting | Debit or credit amount against an account |
| Statement | Account activity and opening and closing balances for a period |

Use decimal amounts and balance each journal entry by currency. Derive account balances from postings and retain reversals as new entries. Define how opening balances and fees are recorded before implementing transfers.

## Delivery stages

1. Agree on account types, currencies, transaction limits and the meaning of available balance.
2. Model customers, accounts, journal entries and postings. Write examples for deposits, withdrawals and transfers.
3. Implement posting and reversal workflows with atomic updates and duplicate transaction references handled consistently.
4. Build account details, transaction history and statement screens.
5. Add reconciliation reports and acceptance scenarios for failed, repeated and reversed transactions.

## Decisions for the product owner

Confirm whether this is a teaching simulation or a system that will handle real funds. Identify the jurisdictions, currencies, settlement partners and applicable operating requirements. Agree on account ownership, overdrafts, transaction dates and statement periods before implementation.
