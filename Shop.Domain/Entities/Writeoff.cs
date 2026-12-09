using System;

namespace Shop.Domain.Entities;

public partial class Writeoff
{
    public int Id { get; set; }

    public int SupplyItemId { get; set; }

    public int Quantity { get; set; }

    public DateTime Date { get; set; }

    public string Reason { get; set; } = null!;

    public virtual Supplyitem SupplyItem { get; set; } = null!;
}
