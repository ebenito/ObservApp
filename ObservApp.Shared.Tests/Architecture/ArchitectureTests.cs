using System.Reflection;
using Mono.Cecil;
using Mono.Cecil.Cil;
using NetArchTest.Rules;
using Xunit;

namespace ObservApp.Shared.Tests.Architecture;

/// <summary>
/// Tests de arquitectura: convierten en fallos de compilación/test las reglas
/// documentales de CLAUDE.md ("Lo que NO hacer") para que no se rompan sin darse cuenta.
/// </summary>
public class ArchitectureTests
{
    private const string SharedAssemblyName = "ObservApp.Shared";

    private static Assembly SharedAssembly() => Assembly.Load(SharedAssemblyName);

    [Fact]
    public void Shared_NoDebeDependerDeApisNativasMaui()
    {
        // "ObservApp.Shared → solo interfaces, nunca APIs nativas".
        // "Microsoft.Maui" como prefijo cubre Microsoft.Maui.Essentials y los
        // sub-espacios actuales (Microsoft.Maui.Storage.Preferences, .Devices.Sensors, …).
        var result = Types.InAssembly(SharedAssembly())
            .ShouldNot()
            .HaveDependencyOn("Microsoft.Maui")
            .GetResult();

        Assert.True(result.IsSuccessful,
            "ObservApp.Shared no debe referenciar APIs nativas de MAUI (Preferences, SecureStorage, Geolocation, …). " +
            "Usar una interfaz en Shared/Services con implementaciones Maui*/Web*/Ssr*. Tipos en conflicto: "
            + string.Join(", ", result.FailingTypeNames ?? []));
    }

    [Fact]
    public void Shared_NoDebeInstanciarHttpClientDirectamente()
    {
        // "new HttpClient() — usar IHttpClientFactory". NetArchTest no inspecciona
        // cuerpos de método, así que escaneamos el IL con Mono.Cecil buscando
        // cualquier newobj sobre un constructor de System.Net.Http.HttpClient.
        var offenders = FindHttpClientInstantiations();

        Assert.True(offenders.Count == 0,
            "No usar 'new HttpClient()' en ObservApp.Shared: inyectar IHttpClientFactory y crear clientes con CreateClient(). " +
            "Instanciado en: " + string.Join(", ", offenders));
    }

    private static List<string> FindHttpClientInstantiations()
    {
        var assemblyPath = Path.Combine(AppContext.BaseDirectory, $"{SharedAssemblyName}.dll");
        Assert.True(File.Exists(assemblyPath), $"No se encontró el ensamblado de Shared en {assemblyPath}");

        var offenders = new List<string>();
        using var module = ModuleDefinition.ReadModule(assemblyPath, new ReaderParameters { ReadSymbols = false });

        foreach (var type in module.GetTypes())
        {
            if (!type.HasMethods)
                continue;

            foreach (var method in type.Methods)
            {
                if (!method.HasBody)
                    continue;

                foreach (var instruction in method.Body.Instructions)
                {
                    if (instruction.OpCode.Code != Code.Newobj)
                        continue;

                    if (instruction.Operand is MethodReference ctor &&
                        ctor.DeclaringType.FullName == "System.Net.Http.HttpClient")
                    {
                        offenders.Add($"{type.FullName}..{method.Name}");
                    }
                }
            }
        }

        return offenders;
    }
}
