using System.Threading.Tasks;
using DbUp;
using DbUp.Engine;
using DbUp.Support;
using Microsoft.Extensions.Options;
using System;
using System.Reflection;
using System.Threading;

namespace CA.MigrationDB
{
    public class App
    {
        private readonly ConnectionStringCollection _settings;

        public App(IOptions<ConnectionStringCollection> settings)
        {
            _settings =settings.Value;
        }

        public async Task RunAsync(string[] args)
        {
            try
            {
               /*Inicio de tareas asincronas*/
                await Task.Run(()=>
                {
                    /*Cadena de conexión desde App.json*/
                    var connectionString = _settings.ConnectionStringSQLServer;
                    // Validación crítica: Si está vacía detiene el proceso con un mensaje claro
                    if (string.IsNullOrWhiteSpace(connectionString))
                    {
                        throw new Exception("Error crítico: La cadena de conexión leída desde App.json está vacía o es nula. Verifica el mapeo de _settings.");
                    }
                    /*Creamos la base de datos si no existe */
                    EnsureDatabase.For.SqlDatabase(connectionString);

                    /*Configuramos el motor de base de datos*/
                    var upgradeEngineBuilder= DeployChanges.To.SqlDatabase(connectionString, null)
                                                //pre deploymend scripts: configurarlos para que siempre se ejecuten en el primer grupo
                                                .WithScriptsEmbeddedInAssembly(Assembly.GetExecutingAssembly(), x=> x.StartsWith($"CA.MigrationDB.SQLScripts.BeforeDeployment"), new SqlScriptOptions{ScriptType= ScriptType.RunOnce, RunGroupOrder=0})
                                                // se ejecuta solo una vez y corre en el segundo grupo  
                                                .WithScriptsEmbeddedInAssembly(Assembly.GetExecutingAssembly(), x=> x.StartsWith($"CA.MigrationDB.SQLScripts.Deployment"), new SqlScriptOptions{ScriptType= ScriptType.RunOnce, RunGroupOrder=1})
                                                 //siempre se ejecutan estos scripts después de que todo se haya implementado
                                                .WithScriptsEmbeddedInAssembly(Assembly.GetExecutingAssembly(), x=> x.StartsWith($"CA.MigrationDB.SQLScripts.PostDeployment"), new SqlScriptOptions{ScriptType= ScriptType.RunAlways, RunGroupOrder=2})
                                                //de forma predeterminada todos los scripts se ejecutan en la misma transacción
                                                .WithTransactionPerScript()
                                                //colocar el lo en la consola
                                                .LogToConsole();
                
                /*construimos el proceso de migración*/
                Console.WriteLine($"Aplicando cambios en la base de datos...");
                var upgrade= upgradeEngineBuilder.Build();

                    if (upgrade.IsUpgradeRequired())
                    {
                        var result= upgrade.PerformUpgrade();

                        /*Mostrar el resultado */
                        if(result.Successful)
                        {
                            Console.BackgroundColor=ConsoleColor.Green;
                            Console.WriteLine($"Ejecución satisfactoria de la migración");
                        }
                        else
                        {
                            Console.BackgroundColor = ConsoleColor.Red;
                            Console.WriteLine($"La migración de base de datos fallo, error; {result.Error}");
                        }
                        Console.ResetColor();

                    }
                    Thread.Sleep(500);
                }).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error al hacer la migración de la base de datos {ex.Message.Trim()}");
                
            }
            finally
            {
                Console.WriteLine($"Presione cualquier tecla para salir");
                Console.ReadLine();
            }
        }
    }
}