namespace Complice.Web.Billing;

/// <summary>
/// The "I understand and accept the terms" checkbox shown in every form that starts a Stripe Checkout
/// (Pages/Shared/_PurchaseTerms.cshtml). <paramref name="Id"/> is unique on the page; <paramref name="Invalid"/> after
/// the box was left empty.
/// </summary>
public sealed record PurchaseTermsBox(string Id, bool Invalid = false);
