using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using aplicativoGestionTienda.Models;
using Microsoft.AspNetCore.Authorization;

namespace aplicativoGestionTienda.Controllers
{
    [Authorize(Roles = "Administrador")]
    public class VentasController : Controller
    {
        private readonly TechNovaDbContext _context;

        public VentasController(TechNovaDbContext context)
        {
            _context = context;
        }

        // GET: Ventas
        public async Task<IActionResult> Index(string buscar, DateTime? fechaInicio, DateTime? fechaFin)
        {
            try
            {
                var ventas = _context.Ventas.Include(v => v.Cliente).AsQueryable();

                if (!String.IsNullOrEmpty(buscar))
                {
                    ventas = ventas.Where(v => v.Cliente.NombreCompleto.Contains(buscar) || v.Cliente.Email.Contains(buscar));
                }

                if (fechaInicio.HasValue)
                {
                    ventas = ventas.Where(v => v.FechaVenta >= fechaInicio.Value);
                }

                if (fechaFin.HasValue)
                {
                    ventas = ventas.Where(v => v.FechaVenta <= fechaFin.Value.AddDays(1));
                }

                return View(await ventas.OrderByDescending(v => v.FechaVenta).ToListAsync());
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "Error al cargar las ventas: " + ex.Message);
                return View(new List<Venta>());
            }
        }

        // GET: Ventas/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var venta = await _context.Ventas
                .Include(v => v.Cliente)
                .Include(v => v.VentaDetalles)
                    .ThenInclude(vd => vd.Producto)
                .FirstOrDefaultAsync(m => m.VentaId == id);
            
            if (venta == null)
            {
                return NotFound();
            }

            return View(venta);
        }

        // GET: Ventas/Create
        public IActionResult Create()
        {
            ViewData["ClienteId"] = new SelectList(_context.Clientes, "ClienteId", "NombreCompleto");
            ViewData["Productos"] = new SelectList(_context.Productos.Where(p => p.Activo && p.Stock > 0), "ProductoId", "Nombre");
            var model = new VentaViewModel();
            return View(model);
        }

        // POST: Ventas/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(VentaViewModel model, string detallesJson)
        {
            // Si viene detallesJson, parsearlo
            if (!string.IsNullOrEmpty(detallesJson) && (model.Detalles == null || !model.Detalles.Any()))
            {
                try
                {
                    var detalles = System.Text.Json.JsonSerializer.Deserialize<List<DetalleVentaItem>>(detallesJson);
                    if (detalles != null)
                    {
                        model.Detalles = detalles;
                    }
                }
                catch (Exception ex)
                {
                    // Si falla el parseo, intentar desde el modelo directamente
                    ModelState.AddModelError("", "Error al procesar los detalles de la venta: " + ex.Message);
                }
            }

            // Si no hay detalles y el modelo viene vacío, validar desde el Request.Form
            if ((model.Detalles == null || !model.Detalles.Any()) && Request.Form.ContainsKey("Detalles[0].ProductoId"))
            {
                model.Detalles = new List<DetalleVentaItem>();
                int index = 0;
                while (Request.Form.ContainsKey($"Detalles[{index}].ProductoId"))
                {
                    var productoId = int.Parse(Request.Form[$"Detalles[{index}].ProductoId"].ToString());
                    var cantidad = int.Parse(Request.Form[$"Detalles[{index}].Cantidad"].ToString());
                    var precioUnitario = decimal.Parse(Request.Form[$"Detalles[{index}].PrecioUnitario"].ToString());
                    var nombreProducto = Request.Form[$"Detalles[{index}].NombreProducto"].ToString();

                    var producto = await _context.Productos.FindAsync(productoId);
                    model.Detalles.Add(new DetalleVentaItem
                    {
                        ProductoId = productoId,
                        NombreProducto = nombreProducto,
                        Cantidad = cantidad,
                        PrecioUnitario = precioUnitario,
                        StockDisponible = producto?.Stock ?? 0
                    });
                    index++;
                }
            }

            if (ModelState.IsValid && model.Detalles != null && model.Detalles.Any())
            {
                using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    // Validar stock de todos los productos
                    foreach (var detalle in model.Detalles)
                    {
                        var producto = await _context.Productos.FindAsync(detalle.ProductoId);
                        if (producto == null || !producto.Activo)
                        {
                            ModelState.AddModelError("", $"El producto {detalle.NombreProducto} no está disponible.");
                            ViewData["ClienteId"] = new SelectList(_context.Clientes, "ClienteId", "NombreCompleto", model.ClienteId);
                            ViewData["Productos"] = new SelectList(_context.Productos.Where(p => p.Activo && p.Stock > 0), "ProductoId", "Nombre");
                            return View(model);
                        }

                        if (producto.Stock < detalle.Cantidad)
                        {
                            ModelState.AddModelError("", $"Stock insuficiente para el producto {detalle.NombreProducto}. Stock disponible: {producto.Stock}");
                            ViewData["ClienteId"] = new SelectList(_context.Clientes, "ClienteId", "NombreCompleto", model.ClienteId);
                            ViewData["Productos"] = new SelectList(_context.Productos.Where(p => p.Activo && p.Stock > 0), "ProductoId", "Nombre");
                            return View(model);
                        }
                    }

                    // Crear la venta
                    var venta = new Venta
                    {
                        ClienteId = model.ClienteId,
                        FechaVenta = DateTime.UtcNow,
                        Total = model.Detalles.Sum(d => d.Subtotal)
                    };

                    _context.Add(venta);
                    await _context.SaveChangesAsync();

                    // Crear los detalles y actualizar stock
                    foreach (var detalleViewModel in model.Detalles)
                    {
                        var producto = await _context.Productos.FindAsync(detalleViewModel.ProductoId);
                        
                        var detalleVenta = new VentaDetalle
                        {
                            VentaId = venta.VentaId,
                            ProductoId = detalleViewModel.ProductoId,
                            NombreProducto = producto!.Nombre,
                            Cantidad = detalleViewModel.Cantidad,
                            PrecioUnitario = detalleViewModel.PrecioUnitario,
                            Subtotal = detalleViewModel.Subtotal
                        };

                        _context.Add(detalleVenta);

                        // Actualizar stock
                        producto.Stock -= detalleViewModel.Cantidad;
                        _context.Update(producto);
                    }

                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();

                    return RedirectToAction(nameof(Details), new { id = venta.VentaId });
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    ModelState.AddModelError("", "Error al crear la venta: " + ex.Message);
                }
            }
            else
            {
                if (model.Detalles == null || !model.Detalles.Any())
                {
                    ModelState.AddModelError("", "Debe agregar al menos un producto a la venta.");
                }
            }

            ViewData["ClienteId"] = new SelectList(_context.Clientes, "ClienteId", "NombreCompleto", model.ClienteId);
            ViewData["Productos"] = new SelectList(_context.Productos.Where(p => p.Activo && p.Stock > 0), "ProductoId", "Nombre");
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> GetProductoInfo(int productoId)
        {
            var producto = await _context.Productos.FindAsync(productoId);
            if (producto == null || !producto.Activo)
            {
                return Json(new { success = false, message = "Producto no encontrado o no disponible" });
            }

            return Json(new
            {
                success = true,
                nombre = producto.Nombre,
                precio = producto.PrecioUnitario,
                stock = producto.Stock
            });
        }

        // GET: Ventas/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var venta = await _context.Ventas.FindAsync(id);
            if (venta == null)
            {
                return NotFound();
            }
            ViewData["ClienteId"] = new SelectList(_context.Clientes, "ClienteId", "ClienteId", venta.ClienteId);
            return View(venta);
        }

        // POST: Ventas/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("VentaId,ClienteId,FechaVenta,Total")] Venta venta)
        {
            if (id != venta.VentaId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(venta);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!VentaExists(venta.VentaId))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            ViewData["ClienteId"] = new SelectList(_context.Clientes, "ClienteId", "ClienteId", venta.ClienteId);
            return View(venta);
        }

        // GET: Ventas/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var venta = await _context.Ventas
                .Include(v => v.Cliente)
                .FirstOrDefaultAsync(m => m.VentaId == id);
            if (venta == null)
            {
                return NotFound();
            }

            return View(venta);
        }

        // POST: Ventas/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var venta = await _context.Ventas
                    .Include(v => v.VentaDetalles)
                    .FirstOrDefaultAsync(v => v.VentaId == id);

                if (venta != null)
                {
                    // Restaurar stock de los productos
                    foreach (var detalle in venta.VentaDetalles)
                    {
                        var producto = await _context.Productos.FindAsync(detalle.ProductoId);
                        if (producto != null)
                        {
                            producto.Stock += detalle.Cantidad;
                            _context.Update(producto);
                        }
                    }

                    _context.Ventas.Remove(venta);
                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();
                }
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                throw;
            }

            return RedirectToAction(nameof(Index));
        }

        private bool VentaExists(int id)
        {
            return _context.Ventas.Any(e => e.VentaId == id);
        }
    }
}
