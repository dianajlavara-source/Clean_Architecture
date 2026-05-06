using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
//using System.Data.SqlClient;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CA.MigrationDB
{
    class Program
    {
        static async Task Main(string[] args)
        {
            var services = ConfigureServices();
            var servicesProvider =services.BuildServiceProvider();
            var configurations = servicesProvider.GetRequiredService<IConfiguration>();
            var temp=    configurations.GetSection("CollectionConnectionStrings");
            var strconnection = temp.GetValue<string>("ConnectionStringSQLServer"); 
            
            if (string.IsNullOrWhiteSpace(strconnection))
            {
                Console.WriteLine("La cadena de conexión está vacía en el archivo de configuración.");
            }
            else
            {
                try
                {
                    // El bloque 'using' garantiza que 'sqlConnection' NUNCA sea nulo y se destruya de la memoria al salir.
                    using (SqlConnection sqlConnection = new SqlConnection(strconnection))
                    {
                        sqlConnection.Open(); // Si falla la conexión aquí, saltará directamente al 'catch' con el error real.

                        if (sqlConnection.State == System.Data.ConnectionState.Open)
                        {
                            Console.WriteLine("Conexión abierta exitosamente.");
                        }

                        // No necesitas poner sqlConnection.Close(); el 'using' lo cierra en automático al llegar a la llave.
                    }
                }
                catch (NullReferenceException)
                {
                    Console.WriteLine("Ocurrió un error nulo. Esto confirma que la librería de SQL falló al parsear tu cadena de conexión.");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error de conexión real: {ex.Message}");
                }
            }
            await servicesProvider.GetService<App>().RunAsync(args);
        }

        public static IConfiguration LoadConfiguration()
        {
            var builder = new ConfigurationBuilder().SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("AppSettings.json",optional:true, reloadOnChange:true);
            return builder.Build();
        }

        private static IServiceCollection ConfigureServices()
        {
            IServiceCollection services =new ServiceCollection();
            var config = LoadConfiguration();
            services.AddSingleton(config);
            services.Configure<ConnectionStringCollection>(options => config.GetSection($"CollectionConnectionStrings").Bind(options) );
            services.AddSingleton<App>();
            return services;
        }
    }
}
