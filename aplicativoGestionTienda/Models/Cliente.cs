using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace aplicativoGestionTienda.Models;

public partial class Cliente
{
    public int ClienteId { get; set; }

    [Required(ErrorMessage = "El nombre completo es obligatorio")]
    [StringLength(150, ErrorMessage = "El nombre no puede exceder 150 caracteres")]
    [Display(Name = "Nombre Completo")]
    public string NombreCompleto { get; set; } = null!;

    [Required(ErrorMessage = "El correo electrónico es obligatorio")]
    [EmailAddress(ErrorMessage = "El formato del correo electrónico no es válido")]
    [StringLength(256, ErrorMessage = "El correo no puede exceder 256 caracteres")]
    [Display(Name = "Correo Electrónico")]
    public string Email { get; set; } = null!;

    [Required(ErrorMessage = "La dirección es obligatoria")]
    [StringLength(300, ErrorMessage = "La dirección no puede exceder 300 caracteres")]
    [Display(Name = "Dirección")]
    public string Direccion { get; set; } = null!;

    [Required(ErrorMessage = "El teléfono es obligatorio")]
    [StringLength(50, ErrorMessage = "El teléfono no puede exceder 50 caracteres")]
    [Display(Name = "Teléfono")]
    public string Telefono { get; set; } = null!;

    public DateTime FechaCreacion { get; set; }

    public virtual ICollection<Venta> Venta { get; set; } = new List<Venta>();
}
