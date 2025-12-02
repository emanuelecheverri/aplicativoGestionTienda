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
    public class ClientesController : Controller
    {
        private readonly TechNovaDbContext _context;

        public ClientesController(TechNovaDbContext context)
        {
            _context = context;
        }

        // GET: Clientes
        public async Task<IActionResult> Index(String buscar)
        {
            try
            {
                var clientes = from cliente in _context.Clientes select cliente;

                if (!String.IsNullOrEmpty(buscar))
                {
                    clientes = clientes.Where(c => c.NombreCompleto.Contains(buscar) || c.Email.Contains(buscar));
                }
                return View(await clientes.ToListAsync());
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "Error al cargar los clientes: " + ex.Message);
                return View(new List<Cliente>());
            }
        }

        // GET: Clientes/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var cliente = await _context.Clientes
                .FirstOrDefaultAsync(m => m.ClienteId == id);
            if (cliente == null)
            {
                return NotFound();
            }

            return View(cliente);
        }

        // GET: Clientes/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Clientes/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("NombreCompleto,Email,Direccion,Telefono")] Cliente cliente)
        {
            if (ModelState.IsValid)
            {
                // Validar email único solo si el email no es null o vacío
                if (!string.IsNullOrEmpty(cliente.Email))
                {
                    try
                    {
                        // Verificar si la tabla existe antes de consultar
                        var canConnect = await _context.Database.CanConnectAsync();
                        if (canConnect)
                        {
                            if (await _context.Clientes.AnyAsync(c => c.Email == cliente.Email))
                            {
                                ModelState.AddModelError("Email", "Ya existe un cliente con este correo electrónico.");
                                return View(cliente);
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        // Si la tabla no existe, simplemente continuar sin validar (la validación se hará al guardar)
                        if (!ex.Message.Contains("Invalid object name") && !ex.Message.Contains("does not exist"))
                        {
                            ModelState.AddModelError("", "Error al validar el email: " + ex.Message);
                            return View(cliente);
                        }
                        // Si es error de tabla no existe, continuar (se creará al guardar)
                    }
                }

                try
                {
                    cliente.FechaCreacion = DateTime.UtcNow;
                    _context.Add(cliente);
                    await _context.SaveChangesAsync();
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateException ex)
                {
                    if (ex.InnerException != null && (ex.InnerException.Message.Contains("UNIQUE KEY") || ex.InnerException.Message.Contains("IX_") || ex.InnerException.Message.Contains("UQ_") || ex.InnerException.Message.Contains("Email")))
                    {
                        ModelState.AddModelError("Email", "Ya existe un cliente con este correo electrónico.");
                    }
                    else
                    {
                        ModelState.AddModelError("", "Error al crear el cliente: " + ex.Message);
                        if (ex.InnerException != null)
                        {
                            ModelState.AddModelError("", "Detalles: " + ex.InnerException.Message);
                        }
                    }
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "Error al crear el cliente: " + ex.Message);
                    if (ex.InnerException != null)
                    {
                        ModelState.AddModelError("", "Detalles: " + ex.InnerException.Message);
                    }
                }
            }
            return View(cliente);
        }

        // GET: Clientes/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var cliente = await _context.Clientes.FindAsync(id);
            if (cliente == null)
            {
                return NotFound();
            }
            return View(cliente);
        }

        // POST: Clientes/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("ClienteId,NombreCompleto,Email,Direccion,Telefono")] Cliente cliente)
        {
            if (id != cliente.ClienteId)
            {
                return NotFound();
            }

            // Validar email único si cambió
            var clienteExistente = await _context.Clientes.FindAsync(id);
            if (clienteExistente == null)
            {
                return NotFound();
            }

            // Validar email único solo si cambió y no es null o vacío
            if (clienteExistente.Email != cliente.Email && !string.IsNullOrEmpty(cliente.Email))
            {
                try
                {
                    if (await _context.Clientes.AnyAsync(c => c.Email == cliente.Email))
                    {
                        ModelState.AddModelError("Email", "Ya existe un cliente con este correo electrónico.");
                    }
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "Error al validar el email: " + ex.Message);
                }
            }

            if (ModelState.IsValid)
            {
                try
                {
                    // Actualizar solo los campos editables, preservar FechaCreacion
                    clienteExistente.NombreCompleto = cliente.NombreCompleto;
                    clienteExistente.Email = cliente.Email;
                    clienteExistente.Direccion = cliente.Direccion;
                    clienteExistente.Telefono = cliente.Telefono;

                    _context.Update(clienteExistente);
                    await _context.SaveChangesAsync();
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ClienteExists(cliente.ClienteId))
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
                    if (ex.InnerException != null && (ex.InnerException.Message.Contains("UNIQUE KEY") || ex.InnerException.Message.Contains("IX_") || ex.InnerException.Message.Contains("UQ_") || ex.InnerException.Message.Contains("Email")))
                    {
                        ModelState.AddModelError("Email", "Ya existe un cliente con este correo electrónico.");
                    }
                    else
                    {
                        ModelState.AddModelError("", "Error al actualizar el cliente: " + ex.Message);
                    }
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "Error al actualizar el cliente: " + ex.Message);
                    if (ex.InnerException != null)
                    {
                        ModelState.AddModelError("", "Detalles: " + ex.InnerException.Message);
                    }
                }
            }
            return View(cliente);
        }

        // GET: Clientes/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var cliente = await _context.Clientes
                .FirstOrDefaultAsync(m => m.ClienteId == id);
            if (cliente == null)
            {
                return NotFound();
            }

            return View(cliente);
        }

        // POST: Clientes/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var cliente = await _context.Clientes.FindAsync(id);
            if (cliente != null)
            {
                _context.Clientes.Remove(cliente);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool ClienteExists(int id)
        {
            return _context.Clientes.Any(e => e.ClienteId == id);
        }
    }
}
