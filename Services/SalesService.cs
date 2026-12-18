using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using RestoManager.Data;
using RestoManager.Models;
using RestoManager.Models.Enums;
using RestoManager.Models.ViewModels;
using RestoManager.Options;

namespace RestoManager.Services;

public sealed class SaleResult
{
    public bool Success { get; init; }
    public string Message { get; init; } = string.Empty;
    public int? OrderId { get; init; }
    public int? InvoiceId { get; init; }

    public static SaleResult Ok(string message, int? orderId = null, int? invoiceId = null) =>
        new() { Success = true, Message = message, OrderId = orderId, InvoiceId = invoiceId };

    public static SaleResult Fail(string message) =>
        new() { Success = false, Message = message };
}

public class SalesService
{
    private readonly ApplicationDbContext _db;
    private readonly RestaurantOptions _options;

    public SalesService(ApplicationDbContext db, IOptions<RestaurantOptions> options)
    {
        _db = db;
        _options = options.Value;
    }

    public async Task<SaleResult> CheckoutAsync(CheckoutForm form)
    {
        var lines = (form.Lines ?? new List<CheckoutLine>())
            .Where(l => l.DishId > 0 && l.Quantity > 0)
            .GroupBy(l => l.DishId)
            .Select(g => new CheckoutLine
            {
                DishId = g.Key,
                Quantity = g.Sum(x => x.Quantity),
                Notes = string.Join(" | ", g
                    .Select(x => x.Notes?.Trim())
                    .Where(n => !string.IsNullOrWhiteSpace(n))
                    .Distinct())
            })
            .ToList();

        if (lines.Count == 0)
            return SaleResult.Fail("Ajoutez au moins un plat à la commande.");

        if (lines.Any(l => l.Quantity <= 0))
            return SaleResult.Fail("Chaque quantité doit être strictement positive.");

        if (form.OrderType == OrderType.DineIn && form.RestaurantTableId is null)
            return SaleResult.Fail("Choisissez une table pour une commande sur place.");

        if (form.RestaurantTableId is int tableId)
        {
            var table = await _db.RestaurantTables
                .AsNoTracking()
                .Where(t => t.Id == tableId)
                .Select(t => new { t.TableNumber, t.Status })
                .FirstOrDefaultAsync();
            if (table is null)
                return SaleResult.Fail("La table sélectionnée n'existe pas.");

            if (form.OrderType == OrderType.DineIn && table.Status == TableStatus.Reserved)
                return SaleResult.Fail($"La table n°{table.TableNumber} est réservée. Annulez la réservation ou choisissez une autre table.");
        }

        var user = await _db.Users.OrderBy(u => u.Id).FirstOrDefaultAsync();
        if (user == null)
            return SaleResult.Fail("Aucun utilisateur n'est enregistré pour créer la commande.");

        var dishIds = lines.Select(l => l.DishId).ToList();
        var dishes = await _db.Dishes
            .Where(d => dishIds.Contains(d.Id))
            .ToDictionaryAsync(d => d.Id);

        foreach (var line in lines)
        {
            if (!dishes.TryGetValue(line.DishId, out var dish) || !dish.IsAvailable)
                return SaleResult.Fail("Un plat sélectionné est indisponible.");

            if (line.Quantity > dish.StockQuantity)
                return SaleResult.Fail($"Stock insuffisant pour {dish.Name}. Disponible : {dish.StockQuantity}.");

            if (!string.IsNullOrEmpty(line.Notes) && line.Notes.Length > 250)
                return SaleResult.Fail("Une note de plat dépasse 250 caractères.");
        }

        var subTotal = lines.Sum(l => dishes[l.DishId].Price * l.Quantity);
        var promo = await FindPromoAsync(form.PromoCode);
        if (!string.IsNullOrWhiteSpace(form.PromoCode) && promo == null)
            return SaleResult.Fail("Ce code promo n'est pas valide.");

        var discount = promo == null
            ? 0m
            : Billing.Round(subTotal * promo.Percent / 100m);

        var bill = Billing.Calculate(subTotal, discount, _options.VatRate, promo?.Code);
        var paymentPlan = BuildPlan(form, bill.Total, requireFull: true);
        if (!paymentPlan.Success)
            return SaleResult.Fail(paymentPlan.Error);

        await using var transaction = await _db.Database.BeginTransactionAsync();

        var now = DateTime.Now;
        var order = new Order
        {
            OrderDate = now,
            UpdatedAt = now,
            Status = OrderStatus.Preparing,
            OrderType = form.OrderType,
            CustomerName = string.IsNullOrWhiteSpace(form.CustomerName)
                ? "Client"
                : form.CustomerName.Trim(),
            RestaurantTableId = form.OrderType == OrderType.DineIn
                ? form.RestaurantTableId
                : null,
            UserId = user.Id,
            Total = bill.Total,
            Discount = bill.Discount,
            TaxRate = bill.TaxRate,
            TaxAmount = bill.TaxAmount,
            PromoCode = bill.PromoCode,
            ReadyAt = now.AddSeconds(Math.Max(1, _options.AutoReadySeconds)),
            IsPaused = false
        };

        foreach (var line in lines)
        {
            var dish = dishes[line.DishId];
            order.Details.Add(new OrderDetail
            {
                DishId = dish.Id,
                Quantity = line.Quantity,
                UnitPrice = dish.Price,
                Notes = string.IsNullOrWhiteSpace(line.Notes) ? null : line.Notes
            });

            dish.StockQuantity -= line.Quantity;
            if (dish.StockQuantity <= 0)
            {
                dish.StockQuantity = 0;
                dish.IsAvailable = false;
            }
        }

        _db.Orders.Add(order);
        await _db.SaveChangesAsync();

        var invoice = new Invoice
        {
            OrderId = order.Id,
            InvoiceNumber = $"FAC-{now:yyyyMMdd}-{order.Id:0000}",
            InvoiceDate = now,
            TotalAmount = bill.SubTotal,
            Discount = bill.Discount,
            TaxRate = bill.TaxRate,
            TaxAmount = bill.TaxAmount,
            FinalAmount = bill.Total,
            PromoCode = bill.PromoCode,
            Status = paymentPlan.Payments.Count == 0
                ? InvoiceStatus.Unpaid
                : InvoiceStatus.Paid
        };

        foreach (var payment in paymentPlan.Payments)
        {
            payment.PaymentDate = now;
            invoice.Payments.Add(payment);
        }

        if (paymentPlan.Payments.Sum(p => p.Amount) > 0
            && paymentPlan.Payments.Sum(p => p.Amount) < bill.Total)
        {
            invoice.Status = InvoiceStatus.PartiallyPaid;
        }

        _db.Invoices.Add(invoice);
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        var change = paymentPlan.Change;
        var message = change > 0
            ? $"Commande #{order.Id} envoyée en cuisine. Facture {invoice.InvoiceNumber} créée. Monnaie à rendre : {change:N2} DH."
            : $"Commande #{order.Id} envoyée en cuisine. Facture {invoice.InvoiceNumber} créée.";

        return SaleResult.Ok(message, order.Id, invoice.Id);
    }

    public async Task<SaleResult> CollectAsync(CollectForm form)
    {
        if (form.OrderId <= 0)
            return SaleResult.Fail("Sélectionnez une commande à encaisser.");

        var order = await _db.Orders
            .Include(o => o.Table)
            .Include(o => o.Invoice)
                .ThenInclude(i => i!.Payments)
            .FirstOrDefaultAsync(o => o.Id == form.OrderId);

        if (order == null)
            return SaleResult.Fail("Commande introuvable.");

        if (order.Status == OrderStatus.Cancelled)
            return SaleResult.Fail("Une commande annulée ne peut pas être encaissée.");

        if (order.Invoice == null)
            return SaleResult.Fail("Cette commande n'a pas encore de facture.");

        var invoice = order.Invoice;
        if (invoice.Status == InvoiceStatus.Paid)
            return SaleResult.Fail("Cette facture est déjà payée.");

        var paid = invoice.Payments
            .Where(p => p.Status == PaymentStatus.Completed)
            .Sum(p => p.Amount);
        var remaining = Billing.Round(invoice.FinalAmount - paid);
        if (remaining <= 0)
            return SaleResult.Fail("Il ne reste rien à payer.");

        var choice = form.PaymentChoice ?? "Cash";
        decimal amount;
        if (choice == "Mixed")
        {
            amount = Billing.Round(form.CashPart + form.CardPart);
        }
        else
        {
            amount = form.Amount <= 0 ? remaining : Billing.Round(form.Amount);
        }

        if (amount <= 0)
            return SaleResult.Fail("Le montant du paiement doit être positif.");

        if (amount > remaining)
            return SaleResult.Fail($"Le paiement dépasse le reste à payer ({remaining:N2} DH).");

        var plan = BuildPlan(new CheckoutForm
        {
            PaymentChoice = choice,
            Tendered = form.Tendered,
            CashPart = form.CashPart,
            CardPart = form.CardPart
        }, amount, requireFull: false);

        if (!paymentCovers(plan, amount))
            return SaleResult.Fail(plan.Error);

        await using var transaction = await _db.Database.BeginTransactionAsync();
        var now = DateTime.Now;
        foreach (var payment in plan.Payments)
        {
            payment.InvoiceId = invoice.Id;
            payment.PaymentDate = now;
            _db.Payments.Add(payment);
            invoice.Payments.Add(payment);
        }

        var newPaid = Billing.Round(paid + plan.Payments.Sum(p => p.Amount));
        invoice.Status = newPaid >= invoice.FinalAmount
            ? InvoiceStatus.Paid
            : InvoiceStatus.PartiallyPaid;

        order.UpdatedAt = now;
        if (invoice.Status == InvoiceStatus.Paid)
            order.Status = OrderStatus.Served;

        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        var table = order.Table == null ? "sans table" : $"table {order.Table.TableNumber}";
        if (invoice.Status == InvoiceStatus.Paid)
        {
            var changeText = plan.Change > 0 ? $" Monnaie à rendre : {plan.Change:N2} DH." : "";
            return SaleResult.Ok(
                $"Paiement enregistré. Facture {invoice.InvoiceNumber} payée, {table} libérée.{changeText}",
                order.Id,
                invoice.Id);
        }

        var left = Billing.Round(invoice.FinalAmount - newPaid);
        return SaleResult.Ok(
            $"Paiement partiel enregistré. Reste à payer : {left:N2} DH.",
            order.Id,
            invoice.Id);
    }

    public async Task<SaleResult> ApplyKitchenAsync(int orderId, string action)
    {
        var order = await _db.Orders.FirstOrDefaultAsync(o => o.Id == orderId);
        if (order == null)
            return SaleResult.Fail("Commande introuvable.");

        if (order.Status is OrderStatus.Served or OrderStatus.Cancelled)
            return SaleResult.Fail("Cette commande ne peut plus changer de statut.");

        var now = DateTime.Now;
        switch (action)
        {
            case "start":
                if (order.Status != OrderStatus.New && !order.IsPaused)
                    return SaleResult.Fail("Seule une commande en pause ou à préparer peut être démarrée.");

                var seconds = order.RemainingSeconds > 0
                    ? order.RemainingSeconds
                    : Math.Max(1, _options.AutoReadySeconds);
                order.Status = OrderStatus.Preparing;
                order.IsPaused = false;
                order.ReadyAt = now.AddSeconds(seconds);
                order.RemainingSeconds = 0;
                break;

            case "pause":
                if (order.Status != OrderStatus.Preparing || order.IsPaused)
                    return SaleResult.Fail("Seule une commande en préparation peut être mise en pause.");

                order.IsPaused = true;
                order.RemainingSeconds = order.ReadyAt.HasValue
                    ? Math.Max(0, (int)Math.Ceiling((order.ReadyAt.Value - now).TotalSeconds))
                    : Math.Max(1, _options.AutoReadySeconds);
                break;

            case "ready":
                if (order.Status is not (OrderStatus.New or OrderStatus.Preparing))
                    return SaleResult.Fail("Cette commande ne peut pas être marquée prête.");

                order.Status = OrderStatus.Ready;
                order.IsPaused = false;
                break;

            case "served":
                if (order.Status != OrderStatus.Ready)
                    return SaleResult.Fail("La commande doit être prête avant d'être servie.");

                order.Status = OrderStatus.Served;
                order.IsPaused = false;
                break;

            case "delay":
                if (order.Status != OrderStatus.Preparing)
                    return SaleResult.Fail("Le retard se signale pendant la préparation.");

                var extra = Math.Max(1, _options.DelayMinutes) * 60;
                order.IsDelayed = true;
                if (order.IsPaused)
                    order.RemainingSeconds += extra;
                else
                    order.ReadyAt = (order.ReadyAt ?? now).AddSeconds(extra);
                break;

            default:
                return SaleResult.Fail("Action de cuisine inconnue.");
        }

        order.UpdatedAt = now;
        await _db.SaveChangesAsync();
        return SaleResult.Ok("Statut de la commande mis à jour.", order.Id);
    }

    private async Task<PromoCode?> FindPromoAsync(string? code)
    {
        if (string.IsNullOrWhiteSpace(code))
            return null;

        var normalized = code.Trim().ToUpperInvariant();
        return await _db.PromoCodes
            .FirstOrDefaultAsync(p => p.IsActive && p.Code.ToUpper() == normalized);
    }

    private static bool paymentCovers(PaymentPlan plan, decimal expected)
    {
        if (!plan.Success)
            return false;

        var sum = plan.Payments.Sum(p => p.Amount);
        return sum == expected;
    }

    private static PaymentPlan BuildPlan(CheckoutForm form, decimal due, bool requireFull)
    {
        var choice = form.PaymentChoice ?? "Later";
        if (choice == "Later")
        {
            if (requireFull)
                return PaymentPlan.Done(0);
            return PaymentPlan.Fail("Choisissez un mode de paiement.");
        }

        if (due <= 0)
            return PaymentPlan.Fail("Le montant à encaisser doit être positif.");

        if (choice == "Cash")
        {
            if (form.Tendered < due)
                return PaymentPlan.Fail($"Le montant reçu ({form.Tendered:N2} DH) est inférieur au total ({due:N2} DH).");

            return PaymentPlan.Done(Billing.Round(form.Tendered - due), new Payment
            {
                Amount = due,
                Method = PaymentMethod.Cash,
                Status = PaymentStatus.Completed,
                TenderedAmount = form.Tendered
            });
        }

        if (choice == "Card")
        {
            return PaymentPlan.Done(0, new Payment
            {
                Amount = due,
                Method = PaymentMethod.Card,
                Status = PaymentStatus.Completed,
                TenderedAmount = due
            });
        }

        if (choice == "Mixed")
        {
            var cash = Billing.Round(form.CashPart);
            var card = Billing.Round(form.CardPart);
            if (cash <= 0 || card <= 0)
                return PaymentPlan.Fail("Le paiement mixte doit comporter un montant en espèces et un montant en carte.");

            if (cash + card != due)
                return PaymentPlan.Fail($"La somme espèces + carte doit être égale à {due:N2} DH.");

            if (form.Tendered < cash)
                return PaymentPlan.Fail("Le montant reçu en espèces est insuffisant pour la part espèces.");

            return PaymentPlan.Done(Billing.Round(form.Tendered - cash),
                new Payment
                {
                    Amount = cash,
                    Method = PaymentMethod.Cash,
                    Status = PaymentStatus.Completed,
                    TenderedAmount = form.Tendered
                },
                new Payment
                {
                    Amount = card,
                    Method = PaymentMethod.Card,
                    Status = PaymentStatus.Completed,
                    TenderedAmount = card
                });
        }

        return PaymentPlan.Fail("Mode de paiement inconnu.");
    }

    private sealed class PaymentPlan
    {
        public bool Success { get; init; }
        public string Error { get; init; } = string.Empty;
        public decimal Change { get; init; }
        public List<Payment> Payments { get; init; } = new();

        public static PaymentPlan Fail(string error) => new() { Success = false, Error = error };

        public static PaymentPlan Done(decimal change, params Payment[] payments) => new()
        {
            Success = true,
            Change = change,
            Payments = payments.ToList()
        };
    }
}
