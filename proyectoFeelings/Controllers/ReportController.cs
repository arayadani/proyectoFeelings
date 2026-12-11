using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using proyectoFeelings.Data;
using proyectoFeelings.Models;
using System.Data;
using System.Globalization;
using System.Text;

namespace proyectoFeelings.Controllers
{
    public class ReportController : Controller
    {
        private readonly AppDbContext _context;
        private readonly SignInManager<User> signInManager;
        private readonly UserManager<User> userManager;
        private readonly RoleManager<IdentityRole> roleManager;
        private readonly IConfiguration _configuration;

        public ReportController(SignInManager<User> signInManager, UserManager<User> userManager, RoleManager<IdentityRole> roleManager, AppDbContext context, IConfiguration configuration)
        {
            this._context = context;
            this.signInManager = signInManager;
            this.userManager = userManager;
            this.roleManager = roleManager;
            _configuration = configuration;
        }
        public IActionResult ReportList()
        {
            ViewBag.Tiendas = _context.Store.ToList();
            return View();

        }

        public async Task<ActionResult> ProductosMasVendidos(
        DateTime? desde,
        DateTime? hasta)
        {
            /// consulta al sql base de datos para sacar el mas vendido 
            string sql = @"
      
                           SELECT
                    Code as 'Codigo',
                    SUM(ISNULL(Quantity, 0) - ISNULL(NewQuantity, 0)) AS 'Total Vendido'
                FROM [FeelingsDB].[dbo].[Record]
                WHERE [Type] = 6
                    AND [DateTime] >= @Desde
                    AND [DateTime] < DATEADD(DAY, 1, @Hasta) 
	                And Code is not null
                GROUP BY Code
                ORDER BY 'Total Vendido' DESC;
                ";

            return ExecuteSQLQuery(sql, desde, hasta, null);
        }
        public async Task<ActionResult> ProductosMenosVendidos(
                DateTime? desde,
                DateTime? hasta)
                    {
                        string sql = @"
                    SELECT
                        Code AS [Codigo],
                        SUM(ISNULL(Quantity, 0) - ISNULL(NewQuantity, 0)) AS [Total Vendido]
                    FROM [FeelingsDB].[dbo].[Record]
                    WHERE [Type] = 6
                        AND [DateTime] >= @Desde
                        AND [DateTime] < DATEADD(DAY, 1, @Hasta)
                        AND Code IS NOT NULL
                    GROUP BY Code
                    ORDER BY [Total Vendido] ASC;
                ";

            return ExecuteSQLQuery(sql, desde, hasta, null);
        }
        public async Task<ActionResult> RebajoAdminProductos(
               DateTime? desde,
               DateTime? hasta)
        {
            string sql = @"
              select r.Code as 'Codigo', r.Comment as 'Comentario', r.DateTime as 'Fecha', r.Author as 'Usuario', r.ReductionReason as 'Motivo', s.StoreName as 'Tienda'
                from Record r, Store s
                where r.CurrentStoreID = s.StoreID
	                AND Type =7   AND [DateTime] >= @Desde
	                AND [DateTime] < DATEADD(DAY, 1, @Hasta);
                ";

            return ExecuteSQLQuery(sql, desde, hasta, null);
        }

        public async Task<ActionResult> VentasTotales(
               DateTime? desde,
               DateTime? hasta)
        {
            string sql = @"
              select r.Code as 'Codigo', r.InvoiceId as 'Numero factura', r.DateTime as 'Fecha', r.Author as 'Usuario', s.StoreName as 'Tienda', (r.Quantity - r.NewQuantity) as 'Productos vendidos', r.Total
from Record r, Store s
where r.CurrentStoreID = s.StoreID
	AND r.Type =6   
	AND r.Code is not null
	AND [DateTime] >= @Desde
	AND [DateTime] < DATEADD(DAY, 1, @Hasta);
                ";

            return ExecuteSQLQuery(sql, desde, hasta, null);
        }

        public async Task<ActionResult> ModificacionProducto(
               DateTime? desde,
               DateTime? hasta)
        {
            string sql = @"
              select r.Code as 'Codigo', r.Comment as 'Comentario', r.DateTime as 'Fecha', r.Author as 'Usuario', s.StoreName as 'Tienda', r.Description as 'Descrípción', r.NewDescription as 'Nueva Descripcion', r.CurrentPrice as 'Precio anterior', r.NewPrice as 'Precio actual', r.Provider as 'Proveedor anterior', r.NewProvider as 'Proveedor actual', r.Status as 'Estado anterior', r.NewStatus as 'Estado actual', r.Category as 'Categoria anterior', r.NewCategory as 'Categoria actual'
from Record r, Store s
where r.CurrentStoreID = s.StoreID
	AND r.Type = 3
	AND r.Code is not null
	AND [DateTime] >= @Desde
	AND [DateTime] < DATEADD(DAY, 1, @Hasta);
                ";

            return ExecuteSQLQuery(sql, desde, hasta, null);
        }

        public async Task<ActionResult> IngresoProducto(
               DateTime? desde,
               DateTime? hasta)
        {
            string sql = @"
             select r.Code as 'Codigo', r.Comment as 'Comentario', r.DateTime as 'Fecha', r.Author as 'Usuario', s.StoreName as 'Tienda', r.Description as 'Descripción', r.CurrentPrice as 'Precio', r.Provider as 'Proveedor', r.Status as 'Estado', r.Category as 'Categoria'
from Record r, Store s
where r.CurrentStoreID = s.StoreID
	AND r.Type = 0
	AND [DateTime] >= @Desde
	AND [DateTime] < DATEADD(DAY, 1, @Hasta);
                ";

            return ExecuteSQLQuery(sql, desde, hasta, null);
        }

        public async Task<ActionResult> InicioDeSesion(
               DateTime? desde,
               DateTime? hasta)
        {
            string sql = @"
                select r.email as 'Correo', r.Comment as 'Comentario', r.DateTime as 'Fecha'
from Record r 
	Where r.Type = 8
	AND [DateTime] >= @Desde
	AND [DateTime] < DATEADD(DAY, 1, @Hasta);
                ";

            return ExecuteSQLQuery(sql, desde, hasta, null);
        }


        public async Task<ActionResult> Traslados(
               DateTime? desde,
               DateTime? hasta)
        {
            string sql = @"
SELECT
    r.Code AS 'Codigo',
    r.Comment AS 'Comentario',
    r.DateTime AS 'Fecha',
    so.StoreName AS 'Tienda origen',
    sd.StoreName AS 'Tienda destino',
    r.Author AS 'Responsable'

FROM Record r

LEFT JOIN Store so
    ON r.CurrentStoreID = so.StoreID

LEFT JOIN Store sd
    ON r.NewStoreID = sd.StoreID

WHERE
    r.Type = 1
    AND r.DateTime >= @Desde
    AND r.DateTime < DATEADD(DAY, 1, @Hasta);
                ";

            return ExecuteSQLQuery(sql, desde, hasta, null
                );
        }

        public async Task<ActionResult> VentasPorTienda(
               DateTime? desde,
               DateTime? hasta,
               int? tienda)
        {
            string sql = @"
                select r.Code as 'Codigo', r.InvoiceId as 'Numero factura', r.DateTime as 'Fecha', r.Author as 'Usuario', s.StoreName as 'Tienda', (r.Quantity - r.NewQuantity) as 'Productos vendidos', r.Total
from Record r, Store s
where r.CurrentStoreID = s.StoreID AND s.StoreID = @Tienda
	AND r.Type =6   
	AND r.Code is not null
	AND [DateTime] >= @Desde
	AND [DateTime] < DATEADD(DAY, 1, @Hasta);
                ";

            return ExecuteSQLQuery(sql, desde, hasta, tienda);
        }


        private string EscapeCsv(string value)
        {
            return "\"" + (value ?? "").Replace("\"", "\"\"") + "\"";
        }
        

        public ActionResult ExecuteSQLQuery( string sql,
            DateTime? desde,
            DateTime? hasta,
            int? tienda)
        {

            Console.WriteLine(sql);
            if (!desde.HasValue || !hasta.HasValue ||
                desde.Value.Date > hasta.Value.Date)
            {
                return BadRequest("Debe indicar un rango de fechas válido.");
            }

            StringBuilder csv = new StringBuilder();

            string connectionString =
                _configuration.GetConnectionString("Default");

            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                using (SqlCommand command = new SqlCommand(sql, connection))
                {
                    command.Parameters.Add("@Desde", SqlDbType.DateTime).Value =
                        desde.Value.Date;

                    command.Parameters.Add("@Hasta", SqlDbType.DateTime).Value =
                        hasta.Value.Date.AddDays(1);

                    command.Parameters.Add("@Tienda", SqlDbType.Int).Value =
                        tienda ?? (object)DBNull.Value;

                    connection.Open();

                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        // Encabezados
                        for (int i = 0; i < reader.FieldCount; i++)
                        {
                            csv.Append(EscapeCsv(reader.GetName(i)));

                            if (i < reader.FieldCount - 1)
                                csv.Append(",");
                        }

                        csv.AppendLine();

                        // Datos
                        while (reader.Read())
                        {
                            for (int i = 0; i < reader.FieldCount; i++)
                            {
                                string value = reader.IsDBNull(i)
                                    ? ""
                                    : Convert.ToString(
                                        reader.GetValue(i),
                                        CultureInfo.InvariantCulture);

                                csv.Append(EscapeCsv(value));

                                if (i < reader.FieldCount - 1)
                                    csv.Append(",");
                            }

                            csv.AppendLine();
                        }
                    }
                }
            }

            byte[] archivo = Encoding.UTF8.GetPreamble()
                .Concat(Encoding.UTF8.GetBytes(csv.ToString()))
                .ToArray();

            return File(
                archivo,
                "text/csv",
                "Reports.csv"
            );
        }
    }
}
