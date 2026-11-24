using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Globalization;
using System.Text;
using Microsoft.Extensions.Configuration;
using System.Data.SqlClient;

namespace proyectoFeelings.Controllers
{
    public class ReportController : Controller
    {
        private readonly IConfiguration _configuration;

        public ReportController(IConfiguration configuration)
        {
            _configuration = configuration;
        }
        public IActionResult ReportList()
        {
            return View();

        }

        public ActionResult DescargarProductosMasVendidos(
        DateTime? desde,
        DateTime? hasta)
        {
            if (!desde.HasValue || !hasta.HasValue ||
             desde.Value.Date > hasta.Value.Date)
            {
                return BadRequest("Debe indicar un rango de fechas válido.");
            }



            string sql = @"
             select * from Product;";
            StringBuilder csv = new StringBuilder();
            string connectionString =
             _configuration.GetConnectionString("Default");
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                using (SqlCommand command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@Desde", desde.Value.Date);
                    command.Parameters.AddWithValue("@Hasta", hasta.Value.Date.AddDays(1));

                    connection.Open();

                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        // Agregar encabezados automáticamente
                        for (int i = 0; i < reader.FieldCount; i++)
                        {
                            csv.Append(EscapeCsv(reader.GetName(i)));

                            if (i < reader.FieldCount - 1)
                                csv.Append(",");
                        }

                        csv.AppendLine();

                        // Agregar todos los registros
                        while (reader.Read())
                        {
                            for (int i = 0; i < reader.FieldCount; i++)
                            {
                                string value = reader.IsDBNull(i)
                                    ? ""
                                    : Convert.ToString(reader.GetValue(i), CultureInfo.InvariantCulture);

                                csv.Append(EscapeCsv(value));

                                if (i < reader.FieldCount - 1)
                                    csv.Append(",");
                            }

                            csv.AppendLine();
                        }
                    }
                }
            }

            // Generar archivo
            byte[] archivo = Encoding.UTF8.GetPreamble()
                .Concat(Encoding.UTF8.GetBytes(csv.ToString()))
                .ToArray();

            return File(
                archivo,
                "text/csv",
                "ReporteInventario.csv"
            );

            return View();
        }

        private string EscapeCsv(string value)
        {
            return "\"" + (value ?? "").Replace("\"", "\"\"") + "\"";
        }
    }
}
