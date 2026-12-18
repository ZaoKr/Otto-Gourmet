using Cafeteria.Api.Models;

namespace Cafeteria.Api.Dtos;

public static class Mapeos
{
    public static string RolDe(this Usuario usuario)
    {
        if (usuario == null)
        {
            return "";
        }

        if (usuario.Empleado != null)
        {
            string rolEmpleado = RolDeEmpleado(usuario.Empleado);

            if (rolEmpleado != "cliente")
            {
                return rolEmpleado;
            }
        }

        return "cliente";
    }

    private static string RolDeEmpleado(Empleado empleado)
    {
        if (empleado == null || !empleado.Estado || empleado.EmpleadoRoles == null)
        {
            return "cliente";
        }

        List<string> roles = empleado.EmpleadoRoles
            .Where(er =>
                er.Rol != null &&
                er.Rol.Estado &&
                !string.IsNullOrWhiteSpace(er.Rol.Nombre))
            .Select(er => er.Rol.Nombre.Trim().ToLowerInvariant())
            .Distinct()
            .ToList();

        if (roles.Contains("admin"))
        {
            return "admin";
        }

        if (roles.Contains("mesero"))
        {
            return "mesero";
        }

        if (roles.Contains("cajero"))
        {
            return "cajero";
        }

        return roles.Count > 0 ? roles[0] : "cliente";
    }

    public static UsuarioDto ToDto(this Usuario usuario)
    {
        if (usuario == null)
        {
            return null;
        }

        return new UsuarioDto
        {
            Id = usuario.Id,
            Nombre = usuario.Nombre ?? "",
            Apellido = usuario.Apellido ?? "",
            Email = usuario.Correo ?? "",
            GeneroId = usuario.GeneroId,
            Rol = usuario.RolDe(),
            EsCliente = usuario.Cliente != null,
            EsEmpleado = usuario.Empleado != null
        };
    }

    public static UsuarioResumenDto ToResumenDto(this Usuario usuario, string rol = null)
    {
        if (usuario == null)
        {
            return null;
        }

        return new UsuarioResumenDto
        {
            Id = usuario.Id,
            Nombre = usuario.Nombre ?? "",
            Apellido = usuario.Apellido ?? "",
            Email = usuario.Correo ?? "",
            Rol = string.IsNullOrWhiteSpace(rol) ? usuario.RolDe() : rol
        };
    }

    public static SesionDto ToDto(this Sesion sesion, Usuario usuario = null)
    {
        if (sesion == null)
        {
            return null;
        }

        return new SesionDto
        {
            Id = sesion.Id,
            UsuarioId = sesion.UsuarioId,
            Token = sesion.Token ?? "",
            FechaInicio = sesion.FechaCreacion,
            FechaExpiracion = sesion.FechaExpiracion,
            Usuario = (usuario ?? sesion.Usuario)?.ToDto()
        };
    }

    public static ClienteDto ToDto(this Cliente cliente)
    {
        if (cliente == null)
        {
            return null;
        }

        return new ClienteDto
        {
            UsuarioId = cliente.UsuarioId,
            Usuario = cliente.Usuario?.ToResumenDto(),
            DatosFiscales = cliente.DatosFiscales?
                .OrderBy(d => d.Id)
                .Select(d => d.ToDto())
                .ToList() ?? new List<DatoFiscalDto>()
        };
    }

    public static EmpleadoDto ToDto(this Empleado empleado)
    {
        if (empleado == null)
        {
            return null;
        }

        string rol = RolDeEmpleado(empleado);

        return new EmpleadoDto
        {
            UsuarioId = empleado.UsuarioId,
            Activo = empleado.Estado,
            Usuario = empleado.User?.ToResumenDto(rol),
            Roles = empleado.EmpleadoRoles?
                .OrderBy(er => er.RolId)
                .Select(er => new EmpleadoRolDto
                {
                    EmpleadoId = er.EmpleadoId,
                    RolId = er.RolId,
                    Rol = er.Rol?.Nombre ?? ""
                })
                .ToList() ?? new List<EmpleadoRolDto>()
        };
    }

    public static GeneroDto ToDto(this Genero genero)
    {
        return genero == null
            ? null
            : new GeneroDto
            {
                Id = genero.Id,
                Nombre = genero.Nombre ?? ""
            };
    }

    public static RolDto ToDto(this Rol rol)
    {
        return rol == null
            ? null
            : new RolDto
            {
                Id = rol.Id,
                Nombre = rol.Nombre ?? "",
                Descripcion = rol.Descripcion ?? "",
                Estado = rol.Estado
            };
    }

    public static EstadoPedidoDto ToDto(this EstadoPedido estado)
    {
        return estado == null
            ? null
            : new EstadoPedidoDto
            {
                Id = estado.Id,
                Nombre = estado.Nombre ?? "",
                Descripcion = estado.Descripcion ?? ""
            };
    }

    public static MetodoPagoDto ToDto(this MetodoPago metodo)
    {
        return metodo == null
            ? null
            : new MetodoPagoDto
            {
                Id = metodo.Id,
                Nombre = metodo.Nombre ?? "",
                Descripcion = metodo.Descripcion ?? ""
            };
    }

    public static UnidadMedidaDto ToDto(this Unidad_Medida unidad)
    {
        return unidad == null
            ? null
            : new UnidadMedidaDto
            {
                Id = unidad.Id,
                Nombre = unidad.Nombre ?? "",
                Abreviatura = unidad.Abreviatura ?? ""
            };
    }

    public static CategoriaDto ToDto(this Categoria categoria, int cantidadProductos = 0)
    {
        if (categoria == null)
        {
            return null;
        }

        return new CategoriaDto
        {
            Id = categoria.Id,
            Nombre = categoria.Nombre ?? "",
            Slug = categoria.Slug ?? "",
            Descripcion = categoria.Descripcion ?? "",
            Estado = categoria.Estado,
            CantidadProductos = cantidadProductos
        };
    }

    public static ProductoDto ToDto(this Producto producto, bool incluirReceta = false)
    {
        if (producto == null)
        {
            return null;
        }

        CategoriaDto categoria = producto.Categoria?.ToDto()
            ?? new CategoriaDto
            {
                Id = producto.CategoriaId,
                Nombre = ""
            };

        return new ProductoDto
        {
            Id = producto.Id,
            Codigo = producto.Codigo ?? "",
            Nombre = producto.Nombre ?? "",
            Descripcion = producto.Descripcion ?? "",
            Precio = producto.Precio,
            ImgUrl = producto.ImgUrl ?? "",
            Disponible = producto.Disponible,
            CategoriaId = producto.CategoriaId,
            Categoria = categoria,
            Receta = incluirReceta && producto.RecetaIngredientes != null
                ? producto.RecetaIngredientes
                    .OrderBy(r => r.InsumoId)
                    .Select(r => r.ToDto())
                    .ToList()
                : new List<RecetaIngredienteDto>()
        };
    }

    public static RecetaIngredienteDto ToDto(this Receta_Ingrediente receta)
    {
        if (receta == null)
        {
            return null;
        }

        return new RecetaIngredienteDto
        {
            ProductoId = receta.ProductoId,
            InsumoId = receta.InsumoId,
            Insumo = receta.Insumo?.Nombre ?? "",
            UnidadMedida = receta.Insumo?.UnidadMedida?.Nombre ?? "",
            Abreviatura = receta.Insumo?.UnidadMedida?.Abreviatura ?? "",
            CantidadRequerida = receta.Cantidad
        };
    }

    public static PedidoDto ToDto(this Pedido pedido)
    {
        if (pedido == null)
        {
            return null;
        }

        UsuarioResumenDto usuario = null;

        if (pedido.Cliente?.Usuario != null)
        {
            usuario = pedido.Cliente.Usuario.ToResumenDto("cliente");
        }
        else if (pedido.Mesero?.User != null)
        {
            usuario = pedido.Mesero.User.ToResumenDto(RolDeEmpleado(pedido.Mesero));
        }

        string metodoPago = pedido.MetodoPago ?? "";

        if (string.IsNullOrWhiteSpace(metodoPago) && pedido.Pagos != null)
        {
            metodoPago = pedido.Pagos
                .Where(p => p.Estado)
                .SelectMany(p => p.DetallePagos ?? Enumerable.Empty<DetallePago>())
                .Select(d => d.MetodoPago?.Nombre)
                .FirstOrDefault(n => !string.IsNullOrWhiteSpace(n)) ?? "";
        }

        List<PedidoMesaDto> mesas = pedido.PedidoMesas?
            .OrderBy(pm => pm.MesaId)
            .Select(pm => pm.ToDto())
            .ToList() ?? new List<PedidoMesaDto>();

        PedidoMesa primeraMesa = pedido.PedidoMesas?
            .OrderBy(pm => pm.MesaId)
            .FirstOrDefault();

        return new PedidoDto
        {
            Id = pedido.Id,
            UsuarioId = pedido.IdCliente ?? pedido.IdMesero ?? 0,
            Usuario = usuario,
            Tipo = mesas.Count > 0 ? "Mesa" : "ParaLlevar",
            NumeroMesa = primeraMesa?.Mesa?.Numero,
            MetodoPago = metodoPago,
            Estado = pedido.Estado?.Nombre ?? "",
            Total = pedido.Total,
            Notas = pedido.NotasGenerales ?? "",
            CreadoEn = pedido.FechaCreacion,
            Items = pedido.Items?
                .OrderBy(i => i.IdProducto)
                .Select(i => i.ToDto())
                .ToList() ?? new List<PedidoItemDto>(),
            Mesas = mesas
        };
    }

    public static PedidoItemDto ToDto(this PedidoItem item)
    {
        if (item == null)
        {
            return null;
        }

        List<PedidoItemNota> notas = item.Notas?
            .OrderBy(n => n.Id)
            .ToList() ?? new List<PedidoItemNota>();

        return new PedidoItemDto
        {
            Id = item.Id,
            PedidoId = item.IdPedido,
            ProductoId = item.IdProducto,
            Producto = item.Producto?.ToDto(),
            Cantidad = item.Cantidad,
            PrecioUnitario = item.PrecioUnitario,
            Notas = string.Join("; ", notas.Select(n => n.Nota)),
            NotasDetalle = notas.Select(n => n.ToDto(item)).ToList()
        };
    }

    public static PedidoItemNotaDto ToDto(this PedidoItemNota nota, PedidoItem item = null)
    {
        if (nota == null)
        {
            return null;
        }

        PedidoItem padre = item ?? nota.PedidoItem;

        return new PedidoItemNotaDto
        {
            Id = nota.Id,
            PedidoId = padre?.IdPedido ?? 0,
            ProductoId = padre?.IdProducto ?? 0,
            Nota = nota.Nota ?? ""
        };
    }

    public static PedidoMesaDto ToDto(this PedidoMesa pedidoMesa)
    {
        return pedidoMesa == null
            ? null
            : new PedidoMesaDto
            {
                PedidoId = pedidoMesa.PedidoId,
                MesaId = pedidoMesa.MesaId,
                NumeroMesa = pedidoMesa.Mesa?.Numero ?? 0,
                Capacidad = pedidoMesa.Mesa?.Capacidad ?? 0
            };
    }

    public static MesaDto ToDto(this Mesa mesa)
    {
        return mesa == null
            ? null
            : new MesaDto
            {
                Id = mesa.Id,
                NumeroMesa = mesa.Numero ?? 0,
                Capacidad = mesa.Capacidad,
                Estado = mesa.Estado
            };
    }

    public static ReservaDto ToDto(this Reserva reserva)
    {
        if (reserva == null)
        {
            return null;
        }

        string clienteNombre = "";

        if (reserva.Cliente?.Usuario != null)
        {
            clienteNombre = (reserva.Cliente.Usuario.Nombre + " " + reserva.Cliente.Usuario.Apellido).Trim();
        }

        return new ReservaDto
        {
            Id = reserva.Id,
            ClienteId = reserva.ClienteId,
            ClienteNombre = clienteNombre,
            MesaId = reserva.MesaId,
            NumeroMesa = reserva.Mesa?.Numero ?? 0,
            FechaHora = reserva.FechaHora,
            CantidadPersonas = reserva.CantidadPersonas,
            Estado = reserva.Estado ?? ""
        };
    }

    public static decimal CalcularStock(this Insumo insumo)
    {
        if (insumo == null)
        {
            return 0m;
        }

        if (insumo.MovimientosInventario == null || insumo.MovimientosInventario.Count == 0)
        {
            return insumo.Stock;
        }

        return insumo.MovimientosInventario.Sum(m =>
            string.Equals(m.TipoMovimiento, "Salida", StringComparison.OrdinalIgnoreCase)
                ? -m.Cantidad
                : m.Cantidad);
    }

    public static InsumoDto ToDto(this Insumo insumo)
    {
        if (insumo == null)
        {
            return null;
        }

        return new InsumoDto
        {
            Id = insumo.Id,
            Codigo = insumo.Codigo ?? "",
            Nombre = insumo.Nombre ?? "",
            Stock = insumo.CalcularStock(),
            StockMinimo = insumo.StockMinimo,
            UnidadMedidaId = insumo.UnidadMedidaId,
            UnidadMedida = insumo.UnidadMedida?.Nombre ?? "",
            Abreviatura = insumo.UnidadMedida?.Abreviatura ?? "",
            Estado = insumo.Estado
        };
    }

    public static MovimientoInventarioDto ToDto(this MovimientoInventario movimiento, decimal stockActual)
    {
        return movimiento == null
            ? null
            : new MovimientoInventarioDto
            {
                Id = movimiento.Id,
                InsumoId = movimiento.InsumoId,
                Insumo = movimiento.Insumo?.Nombre ?? "",
                UsuarioId = movimiento.UsuarioId,
                Usuario = movimiento.Usuario?.Nombre ?? "",
                TipoMovimiento = movimiento.TipoMovimiento ?? "",
                Cantidad = movimiento.Cantidad,
                StockActual = stockActual,
                Fecha = movimiento.Fecha,
                Motivo = movimiento.Descripcion ?? ""
            };
    }

    public static CajaTurnoDto ToDto(this CajaTurno caja)
    {
        if (caja == null)
        {
            return null;
        }

        List<Pago> pagosActivos = caja.Pagos?
            .Where(p => p.Estado)
            .ToList() ?? new List<Pago>();

        return new CajaTurnoDto
        {
            Id = caja.Id,
            EmpleadoId = caja.EmpleadoId,
            Empleado = caja.Empleado?.User?.Nombre ?? "",
            FechaApertura = caja.FechaApertura,
            FechaCierre = caja.FechaCierre,
            MontoInicial = caja.MontoApertura,
            MontoFinalDeclarado = caja.MontoCierre,
            Estado = caja.Estado ? "Abierta" : "Cerrada",
            TotalPagos = pagosActivos.Sum(p => p.DetallePagos?.Sum(d => d.Monto) ?? 0m),
            CantidadPagos = pagosActivos.Count
        };
    }

    public static PagoDto ToDto(this Pago pago)
    {
        if (pago == null)
        {
            return null;
        }

        List<DetallePago> detalles = pago.DetallePagos?
            .OrderBy(d => d.MetodoPagoId)
            .ToList() ?? new List<DetallePago>();

        return new PagoDto
        {
            Id = pago.Id,
            PedidoId = pago.PedidoId,
            TurnoCajaId = pago.TurnoCajaId,
            FechaPago = pago.FechaPago,
            Estado = pago.Estado,
            Total = detalles.Sum(d => d.Monto),
            Detalles = detalles.Select(d => d.ToDto()).ToList(),
            Factura = pago.Factura?.ToDto()
        };
    }

    public static DetallePagoDto ToDto(this DetallePago detalle)
    {
        return detalle == null
            ? null
            : new DetallePagoDto
            {
                PagoId = detalle.PagoId,
                MetodoPagoId = detalle.MetodoPagoId,
                MetodoPago = detalle.MetodoPago?.Nombre ?? "",
                Monto = detalle.Monto,
                Referencia = detalle.Referencia ?? ""
            };
    }

    public static FacturaDto ToDto(this Factura factura)
    {
        return factura == null
            ? null
            : new FacturaDto
            {
                Id = factura.Id,
                PagoId = factura.PagoId,
                DatoFiscalId = factura.DatoFiscalId,
                DatoFiscal = factura.DatoFiscal?.ToDto(),
                NumeroFactura = factura.NumeroFactura ?? "",
                CodigoAutorizacion = factura.CodigoControl ?? "",
                FechaEmision = factura.FechaEmision,
                Estado = factura.Estado ? "Emitida" : "Anulada"
            };
    }

    public static DatoFiscalDto ToDto(this DatoFiscal dato)
    {
        return dato == null
            ? null
            : new DatoFiscalDto
            {
                Id = dato.Id,
                ClienteId = dato.ClienteId,
                RazonSocial = dato.RazonSocial ?? "",
                NumeroDocumento = dato.NumeroDocumento ?? "",
                TipoDocumento = dato.TipoDocumento ?? ""
            };
    }
}
