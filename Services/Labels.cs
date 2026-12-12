using RestoManager.Models.Enums;

namespace RestoManager.Services;

public static class Labels
{
    public static string Order(OrderStatus status) => status switch
    {
        OrderStatus.New => "À préparer",
        OrderStatus.Preparing => "En cuisine",
        OrderStatus.Ready => "Prête à servir",
        OrderStatus.Served => "Servie",
        OrderStatus.Cancelled => "Annulée",
        _ => status.ToString()
    };

    public static string OrderCss(OrderStatus status) => status switch
    {
        OrderStatus.Ready => "status-ready",
        OrderStatus.Served => "status-served",
        OrderStatus.Cancelled => "status-cancelled",
        _ => "status-progress"
    };

    public static string Invoice(InvoiceStatus status) => status switch
    {
        InvoiceStatus.Paid => "Payée",
        InvoiceStatus.PartiallyPaid => "Partielle",
        _ => "En attente"
    };

    public static string InvoiceCss(InvoiceStatus status) => status switch
    {
        InvoiceStatus.Paid => "status-paid",
        InvoiceStatus.PartiallyPaid => "status-progress",
        _ => "status-unpaid"
    };

    public static string Pay(PaymentMethod method) => method switch
    {
        PaymentMethod.Cash => "Espèces",
        PaymentMethod.Card => "Carte bancaire",
        _ => method.ToString()
    };

    public static string Type(OrderType type) => type switch
    {
        OrderType.DineIn => "Sur place",
        OrderType.Takeaway => "À emporter",
        OrderType.Delivery => "Livraison",
        _ => type.ToString()
    };

    public static string Methods(IEnumerable<PaymentMethod> methods)
    {
        var list = methods.Distinct().ToList();
        if (list.Count == 0)
            return "Non réglée";
        if (list.Count > 1)
            return "Paiement mixte";
        return Pay(list[0]);
    }
}
