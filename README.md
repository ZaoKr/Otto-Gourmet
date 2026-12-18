# Otto-Gourmet

Otto-Gourmet es un sistema web para administrar el funcionamiento diario de un restaurante. Permite organizar las mesas y reservas, tomar los pedidos para cocina, controlar la caja con distintos métodos de pago, emitir facturas y llevar la cuenta de los ingredientes que se gastan en cada plato.

## Distribución de trabajo del equipo

| Integrante | Área asignada | Qué está haciendo |
| :--- | :--- | :--- |
| **Yeimi Rivera** | Base de Datos y Modelos | Diseñó el diagrama completo de 26 tablas para la base de datos y está creando las clases que representan cada una de esas tablas en el sistema. |
| **Leonardo Julio Azurduy** | Lógica y Conexión (Backend) | Está preparando las rutas y los formatos de datos necesarios para recibir, validar y guardar la información de pedidos, pagos e inventario, evitando crear archivos innecesarios para las tablas que solo sirven de enlace. |
| **Emanuel Rafael Kilibarda Rocha** | Interfaz Visual (Frontend) | Está desarrollando las pantallas que usarán los meseros, cajeros y administradores para gestionar las mesas, el menú, los cobros y el almacén. |

## Backend

El backend está en `backend/src/Cafeteria.Api` y usa .NET con Entity Framework Core. Por defecto trabaja con SQLite (`cafeteria.db`); si existe la variable `DATABASE_URL`, usa PostgreSQL.

### Ejecutar

```powershell
dotnet run --project backend/src/Cafeteria.Api
```

La API queda disponible en `http://localhost:5196`. Al arrancar se crea la base si no existe y se cargan datos de prueba de forma idempotente.

### Usuarios de prueba

| Rol | Correo | Contraseña |
| :--- | :--- | :--- |
| Administrador | `admin@cafeteria.com` | `Admin123!` |
| Cliente | `cliente@cafeteria.com` | `Cliente123!` |
| Mesero | `mesero@cafeteria.com` | `Mesero123!` |
| Cajero | `cajero@cafeteria.com` | `Cajero123!` |

### Reiniciar la base local

Si necesitas empezar de cero, detén la API, borra `backend/src/Cafeteria.Api/cafeteria.db` y vuelve a ejecutarla. También puedes usar `backend/src/Cafeteria.Api/Cafeteria.Api.http` para probar los endpoints.

> Si usas PostgreSQL, el esquema de 26 tablas reemplaza al anterior. Hay que reiniciar la base una vez para que `EnsureCreated` cree las tablas nuevas.

### Endpoints principales

- `api/auth`: registro, login, sesión y logout.
- `api/categorias`, `api/productos` y `api/productos/{id}/receta`: catálogo.
- `api/pedidos`: pedidos, estados y asignación de mesa.
- `api/mesas`, `api/reservas`: mesas y reservas.
- `api/insumos`, `api/inventario/movimientos`: insumos, stock calculado y movimientos.
- `api/caja/turnos`: apertura y cierre de caja.
- `api/pagos`: pagos y métodos de pago.
- `api/facturas`: facturas y datos fiscales.
- `api/admin/resumen`: resumen del día.

Los controladores devuelven DTOs; no exponen entidades de Entity Framework ni el hash de contraseña. El contrato JSON que ya consume el frontend se mantiene.

