using System.ComponentModel.DataAnnotations;

namespace aplicativoGestionTienda.Models;

public class VentaViewModel
{
    [Required(ErrorMessage = "Debe seleccionar un cliente")]
    [Display(Name = "Cliente")]
    public int ClienteId { get; set; }

    public List<DetalleVentaItem> Detalles { get; set; } = new List<DetalleVentaItem>();
}

public class DetalleVentaItem
{
    [Required(ErrorMessage = "Debe seleccionar un producto")]
    public int ProductoId { get; set; }

    public string NombreProducto { get; set; } = string.Empty;

    [Required(ErrorMessage = "La cantidad es obligatoria")]
    [Range(1, int.MaxValue, ErrorMessage = "La cantidad debe ser mayor a cero")]
    public int Cantidad { get; set; }

    [Required(ErrorMessage = "El precio es obligatorio")]
    [Range(0.01, double.MaxValue, ErrorMessage = "El precio debe ser mayor a cero")]
    public decimal PrecioUnitario { get; set; }

    public decimal Subtotal => Cantidad * PrecioUnitario;

    public int StockDisponible { get; set; }
}


