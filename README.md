# Otto-Gourmet

Otto-Gourmet es un sistema web para administrar el funcionamiento diario de un restaurante. Permite organizar las mesas y reservas, tomar los pedidos para cocina, controlar la caja con distintos métodos de pago, emitir facturas y llevar la cuenta de los ingredientes que se gastan en cada plato.

## Distribución de trabajo del equipo

| Integrante | Área asignada | Qué está haciendo |
| :--- | :--- | :--- |
| **Yeimi Rivera** | Base de Datos y Modelos | Diseñó el diagrama completo de 26 tablas para la base de datos y creó las clases que representan cada una de esas tablas en el sistema. |
| **Leonardo Julio Azurduy** | Lógica y Conexión (Backend) | Preparó las rutas y los formatos de datos necesarios para recibir, validar y guardar la información de pedidos, pagos e inventario, evitando crear archivos innecesarios para las tablas que solo sirven de enlace. |
| **Emanuel Rafael Kilibarda Rocha** | Interfaz Visual (Frontend) y Revisión | Desarrolla las pantallas en Vue 3 para gestionar mesas, menú, cobros y almacén. También revisa uno por uno cada pull request y corrige errores en todo el proyecto. |

## Backend

El backend está en `backend/src/Cafeteria.Api` y usa .NET con Entity Framework Core. Por defecto trabaja con SQLite (`cafeteria.db`); si existe la variable `DATABASE_URL`, usa PostgreSQL.

### Ejecutar el backend

```bash
dotnet run --project backend/src/Cafeteria.Api
```

*(Si tienes una versión de .NET SDK más nueva sin el runtime 10 instalado, ejecútalo con `DOTNET_ROLL_FORWARD=Major dotnet run --project backend/src/Cafeteria.Api`.)*

La API queda disponible en `http://localhost:5196`. Al arrancar crea la base si no existe y carga los datos de prueba de forma idempotente.

### Usuarios de prueba

| Rol | Correo | Contraseña |
| :--- | :--- | :--- |
| Administrador | `admin@cafeteria.com` | `Admin123!` |
| Cliente | `cliente@cafeteria.com` | `Cliente123!` |
| Mesero | `mesero@cafeteria.com` | `Mesero123!` |
| Cajero | `cajero@cafeteria.com` | `Cajero123!` |

### Reiniciar la base local

Si necesitas empezar de cero, detén la API, borra `backend/src/Cafeteria.Api/cafeteria.db` y vuelve a ejecutarla. La base local está en `.gitignore` para no ensuciar el repositorio. También puedes probar los endpoints con `backend/src/Cafeteria.Api/Cafeteria.Api.http`.

> Si usas PostgreSQL, el esquema de 26 tablas reemplaza al anterior. Hay que reiniciar la base una vez para que `EnsureCreated` cree las tablas nuevas.
>
> Esta revisión agrega índices únicos filtrados (un pago activo por pedido y una caja abierta por empleado) y un índice único de documentos fiscales por cliente. Si ya tienes una base creada antes de esta revisión, vuelve a crearla para que se apliquen.

### Endpoints principales

- `api/auth`: registro, login (limitado a 10 intentos por minuto e IP), sesión (`yo`) y logout.
- `api/generos`: listado público de géneros.
- `api/clientes`: listado de clientes (solo personal).
- `api/roles` y `api/empleados`: consulta de roles, empleados y asignación de roles (solo administrador).
- `api/categorias`, `api/productos` y `api/productos/{id}/receta`: catálogo y recetas (imagen opcional al crear, precio obligatorio mayor a 0).
- `api/pedidos`: pedidos con soporte de varias mesas, validación de ocupación, estados (incluye `Pagado`), asignación de mesas y descuento de inventario según la receta al crear el pedido (se repone si se cancela).
- `api/mesas` y `api/reservas`: mesas y reservas.
- `api/insumos`, `api/insumos/unidades` y `api/inventario/movimientos`: insumos, stock calculado y movimientos.
- `api/caja/turnos`: apertura, consulta de turno abierto (el administrador también puede consultar el último turno abierto de otro empleado) y cierre de caja.
- `api/pagos` y `api/pagos/metodos`: cobros divididos de pedidos entregados, anulación (devuelve el pedido a `Pendiente`) y métodos de pago.
- `api/facturas`: facturas y datos fiscales.
- `api/admin/resumen`: resumen del día (`ventasHoy` suma únicamente pagos activos del día y `pedidosHoy` excluye los cancelados).

Los controladores devuelven DTOs tipados (`ActionResult<TDto>`), usan `MensajeDto` para respuestas de error o avisos, validan los datos de entrada con DataAnnotations y nunca exponen entidades de Entity Framework ni el hash de contraseña. Los roles se devuelven con su nombre real (`admin`, `mesero`, `cajero`, `cliente`).

## Frontend

La interfaz está en `frontend/` y usa Vite + Vue 3 + Vue Router con JavaScript plano y `fetch` nativo, sin librerías externas de diseño.

### Ejecutar el frontend

1. Entra a la carpeta del frontend:
   ```bash
   cd frontend
   ```
2. Crea tu archivo `.env` copiando el de ejemplo (ya apunta a `http://localhost:5196/api`):
   - En Linux/macOS:
     ```bash
     cp .env.example .env
     ```
   - En Windows (PowerShell):
     ```powershell
     Copy-Item .env.example .env
     ```
3. Instala las dependencias y levanta el servidor:
   ```bash
   npm install
   npm run dev
   ```

La web queda abierta en `http://localhost:5173` (asegúrate de tener el backend encendido en otra terminal). Para generar la compilación de producción corre `npm run build`.
