using Microsoft.EntityFrameworkCore;
using aplicativoGestionTienda.Models;

namespace aplicativoGestionTienda.Helpers
{
    public static class DatabaseHelper
    {
        public static async Task EnsureTablesExistAsync(TechNovaDbContext context)
        {
            try
            {
                // Crear las tablas usando SQL directo (IF NOT EXISTS evita errores si ya existen)
                await CreateTablesIfNotExistAsync(context);
            }
            catch (Exception ex)
            {
                // Log el error pero no detener la aplicación
                // Las tablas se intentarán crear de nuevo en el siguiente inicio
                throw;
            }
        }

        private static async Task CreateTablesIfNotExistAsync(TechNovaDbContext context)
        {
            // Crear tabla Clientes
            await context.Database.ExecuteSqlRawAsync(@"
                IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Clientes]') AND type in (N'U'))
                BEGIN
                    CREATE TABLE [dbo].[Clientes] (
                        [ClienteId] int IDENTITY(1,1) NOT NULL,
                        [NombreCompleto] nvarchar(150) NOT NULL,
                        [Email] nvarchar(256) NOT NULL,
                        [Direccion] nvarchar(300) NOT NULL,
                        [Telefono] nvarchar(50) NOT NULL,
                        [FechaCreacion] datetime2(0) NOT NULL DEFAULT (sysutcdatetime()),
                        CONSTRAINT [PK__Clientes__71ABD0873C160EEC] PRIMARY KEY ([ClienteId])
                    );
                    CREATE UNIQUE INDEX [UQ__Clientes__A9D10534EB3FD281] ON [dbo].[Clientes]([Email]);
                END;
            ");

            // Crear tabla Productos
            await context.Database.ExecuteSqlRawAsync(@"
                IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Productos]') AND type in (N'U'))
                BEGIN
                    CREATE TABLE [dbo].[Productos] (
                        [ProductoId] int IDENTITY(1,1) NOT NULL,
                        [Nombre] nvarchar(150) NOT NULL,
                        [Descripcion] nvarchar(500) NOT NULL,
                        [PrecioUnitario] decimal(18,2) NOT NULL,
                        [Stock] int NOT NULL,
                        [Codigo] nvarchar(50) NOT NULL,
                        [Activo] bit NOT NULL DEFAULT 1,
                        [FechaCreacion] datetime2(0) NOT NULL DEFAULT (sysutcdatetime()),
                        CONSTRAINT [PK__Producto__A430AEA353DB7DB4] PRIMARY KEY ([ProductoId])
                    );
                    CREATE UNIQUE INDEX [UQ__Producto__06370DAC105516BE] ON [dbo].[Productos]([Codigo]);
                END;
            ");

            // Crear tabla Ventas
            await context.Database.ExecuteSqlRawAsync(@"
                IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Ventas]') AND type in (N'U'))
                BEGIN
                    CREATE TABLE [dbo].[Ventas] (
                        [VentaId] int IDENTITY(1,1) NOT NULL,
                        [ClienteId] int NOT NULL,
                        [FechaVenta] datetime2(0) NOT NULL DEFAULT (sysutcdatetime()),
                        [Total] decimal(18,2) NOT NULL,
                        CONSTRAINT [PK__Ventas__5B4150AC69250925] PRIMARY KEY ([VentaId]),
                        CONSTRAINT [FK_Ventas_Cliente] FOREIGN KEY ([ClienteId]) REFERENCES [dbo].[Clientes]([ClienteId])
                    );
                    CREATE INDEX [IX_Ventas_ClienteId] ON [dbo].[Ventas]([ClienteId]);
                END;
            ");

            // Crear tabla VentaDetalles
            await context.Database.ExecuteSqlRawAsync(@"
                IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[VentaDetalles]') AND type in (N'U'))
                BEGIN
                    CREATE TABLE [dbo].[VentaDetalles] (
                        [VentaDetalleId] int IDENTITY(1,1) NOT NULL,
                        [VentaId] int NOT NULL,
                        [ProductoId] int NOT NULL,
                        [NombreProducto] nvarchar(150) NOT NULL,
                        [Cantidad] int NOT NULL,
                        [PrecioUnitario] decimal(18,2) NOT NULL,
                        [Subtotal] decimal(18,2) NOT NULL,
                        CONSTRAINT [PK__VentaDet__2DF62C37366C2AEE] PRIMARY KEY ([VentaDetalleId]),
                        CONSTRAINT [FK_VentaDetalles_Producto] FOREIGN KEY ([ProductoId]) REFERENCES [dbo].[Productos]([ProductoId]),
                        CONSTRAINT [FK_VentaDetalles_Venta] FOREIGN KEY ([VentaId]) REFERENCES [dbo].[Ventas]([VentaId])
                    );
                    CREATE INDEX [IX_VentaDetalles_ProductoId] ON [dbo].[VentaDetalles]([ProductoId]);
                    CREATE INDEX [IX_VentaDetalles_VentaId] ON [dbo].[VentaDetalles]([VentaId]);
                END;
            ");
        }
    }
}

