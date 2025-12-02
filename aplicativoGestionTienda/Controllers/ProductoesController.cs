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
    public class ProductoesController : Controller
    {
        private readonly TechNovaDbContext _context;

        public ProductoesController(TechNovaDbContext context)
        {
            _context = context;
        }

        // GET: Productoes
        public async Task<IActionResult> Index(string buscar)
        {
            try
            {
                var productos = from producto in _context.Productos select producto;

                if (!String.IsNullOrEmpty(buscar))
                {
                    productos = productos.Where(p => p.Nombre.Contains(buscar) || p.Codigo.Contains(buscar) || p.Descripcion.Contains(buscar));
                }

                return View(await productos.ToListAsync());
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "Error al cargar los productos: " + ex.Message);
                return View(new List<Producto>());
            }
        }

        // GET: Productoes/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var producto = await _context.Productos
                .FirstOrDefaultAsync(m => m.ProductoId == id);
            if (producto == null)
            {
                return NotFound();
            }

            return View(producto);
        }

        // GET: Productoes/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Productoes/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Nombre,Descripcion,PrecioUnitario,Stock,Codigo")] Producto producto)
        {
            if (ModelState.IsValid)
            {
                // Validar que el stock no sea negativo
                if (producto.Stock < 0)
                {
                    ModelState.AddModelError("Stock", "El stock no puede ser negativo");
                    return View(producto);
                }

                // Validar que el precio sea positivo
                if (producto.PrecioUnitario <= 0)
                {
                    ModelState.AddModelError("PrecioUnitario", "El precio debe ser mayor a cero");
                    return View(producto);
                }

                // Validar código único solo si el código no es null o vacío
                if (!string.IsNullOrEmpty(producto.Codigo))
                {
                    try
                    {
                        // Verificar si la tabla existe antes de consultar
                        var canConnect = await _context.Database.CanConnectAsync();
                        if (canConnect)
                        {
                            if (await _context.Productos.AnyAsync(p => p.Codigo == producto.Codigo))
                            {
                                ModelState.AddModelError("Codigo", "Ya existe un producto con este código.");
                                return View(producto);
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        // Si la tabla no existe, simplemente continuar sin validar (la validación se hará al guardar)
                        if (!ex.Message.Contains("Invalid object name") && !ex.Message.Contains("does not exist"))
                        {
                            ModelState.AddModelError("", "Error al validar el código: " + ex.Message);
                            return View(producto);
                        }
                        // Si es error de tabla no existe, continuar (se creará al guardar)
                    }
                }

                try
                {
                    producto.Activo = true;
                    producto.FechaCreacion = DateTime.UtcNow;
                    _context.Add(producto);
                    await _context.SaveChangesAsync();
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateException ex)
                {
                    if (ex.InnerException != null && (ex.InnerException.Message.Contains("UNIQUE KEY") || ex.InnerException.Message.Contains("IX_") || ex.InnerException.Message.Contains("UQ_")))
                    {
                        ModelState.AddModelError("Codigo", "Ya existe un producto con este código.");
                    }
                    else
                    {
                        ModelState.AddModelError("", "Error al crear el producto: " + ex.Message);
                    }
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "Error al crear el producto: " + ex.Message);
                    if (ex.InnerException != null)
                    {
                        ModelState.AddModelError("", "Detalles: " + ex.InnerException.Message);
                    }
                }
            }
            return View(producto);
        }

        // GET: Productoes/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var producto = await _context.Productos.FindAsync(id);
            if (producto == null)
            {
                return NotFound();
            }
            return View(producto);
        }

        // POST: Productoes/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("ProductoId,Nombre,Descripcion,PrecioUnitario,Stock,Codigo,Activo")] Producto producto)
        {
            if (id != producto.ProductoId)
            {
                return NotFound();
            }

            // Validar que el stock no sea negativo
            if (producto.Stock < 0)
            {
                ModelState.AddModelError("Stock", "El stock no puede ser negativo");
            }

            // Validar que el precio sea positivo
            if (producto.PrecioUnitario <= 0)
            {
                ModelState.AddModelError("PrecioUnitario", "El precio debe ser mayor a cero");
            }

            // Validar código único si cambió
            var productoExistente = await _context.Productos.FindAsync(id);
            if (productoExistente == null)
            {
                return NotFound();
            }

            // Validar código único solo si cambió y no es null o vacío
            if (productoExistente.Codigo != producto.Codigo && !string.IsNullOrEmpty(producto.Codigo))
            {
                try
                {
                    if (await _context.Productos.AnyAsync(p => p.Codigo == producto.Codigo))
                    {
                        ModelState.AddModelError("Codigo", "Ya existe un producto con este código.");
                    }
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "Error al validar el código: " + ex.Message);
                }
            }

            if (ModelState.IsValid)
            {
                try
                {
                    // Actualizar solo los campos editables, preservar FechaCreacion
                    productoExistente.Nombre = producto.Nombre;
                    productoExistente.Descripcion = producto.Descripcion;
                    productoExistente.PrecioUnitario = producto.PrecioUnitario;
                    productoExistente.Stock = producto.Stock;
                    productoExistente.Codigo = producto.Codigo;
                    productoExistente.Activo = producto.Activo;

                    _context.Update(productoExistente);
                    await _context.SaveChangesAsync();
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ProductoExists(producto.ProductoId))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                catch (DbUpdateException ex)
                {
                    if (ex.InnerException != null && (ex.InnerException.Message.Contains("UNIQUE KEY") || ex.InnerException.Message.Contains("IX_") || ex.InnerException.Message.Contains("UQ_")))
                    {
                        ModelState.AddModelError("Codigo", "Ya existe un producto con este código.");
                    }
                    else
                    {
                        ModelState.AddModelError("", "Error al actualizar el producto: " + ex.Message);
                    }
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "Error al actualizar el producto: " + ex.Message);
                    if (ex.InnerException != null)
                    {
                        ModelState.AddModelError("", "Detalles: " + ex.InnerException.Message);
                    }
                }
            }
            return View(producto);
        }

        // GET: Productoes/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var producto = await _context.Productos
                .FirstOrDefaultAsync(m => m.ProductoId == id);
            if (producto == null)
            {
                return NotFound();
            }

            return View(producto);
        }

        // POST: Productoes/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var producto = await _context.Productos.FindAsync(id);
            if (producto != null)
            {
                _context.Productos.Remove(producto);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool ProductoExists(int id)
        {
            return _context.Productos.Any(e => e.ProductoId == id);
        }
    }
}
