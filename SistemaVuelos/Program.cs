using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace SistemaVuelosBaratos
{
    class Vuelo
    {
        public string Destino { get; set; }
        public int Precio { get; set; }

        public Vuelo(string destino, int precio)
        {
            Destino = destino;
            Precio = precio;
        }
    }

    class GrafoVuelos
    {
        private Dictionary<string, List<Vuelo>> adyacencias;

        public GrafoVuelos()
        {
            adyacencias = new Dictionary<string, List<Vuelo>>();
        }

        public void AgregarCiudad(string ciudad)
        {
            if (!adyacencias.ContainsKey(ciudad))
            {
                adyacencias[ciudad] = new List<Vuelo>();
            }
        }

        public void AgregarVuelo(string origen, string destino, int precio)
        {
            AgregarCiudad(origen);
            AgregarCiudad(destino);
            
            adyacencias[origen].Add(new Vuelo(destino, precio));
            adyacencias[destino].Add(new Vuelo(origen, precio));
        }

        public List<string> ObtenerCiudades()
        {
            return adyacencias.Keys.ToList();
        }

        public List<Vuelo> ObtenerVuelos(string ciudad)
        {
            if (adyacencias.ContainsKey(ciudad))
                return adyacencias[ciudad];
            return new List<Vuelo>();
        }

        public (int costo, List<string> ruta) VueloMasBarato(string origen, string destino)
        {
            if (!adyacencias.ContainsKey(origen) || !adyacencias.ContainsKey(destino))
                return (int.MaxValue, null);

            var distancias = new Dictionary<string, int>();
            var padres = new Dictionary<string, string>();
            var visitados = new HashSet<string>();
            var cola = new SortedSet<(int distancia, string ciudad)>();

            foreach (var ciudad in adyacencias.Keys)
            {
                distancias[ciudad] = int.MaxValue;
                padres[ciudad] = null;
            }
            distancias[origen] = 0;
            cola.Add((0, origen));

            while (cola.Count > 0)
            {
                var (distActual, ciudadActual) = cola.First();
                cola.Remove((distActual, ciudadActual));

                if (visitados.Contains(ciudadActual))
                    continue;
                    
                visitados.Add(ciudadActual);

                if (ciudadActual == destino)
                    break;

                foreach (var vuelo in adyacencias[ciudadActual])
                {
                    int nuevaDist = distActual + vuelo.Precio;
                    if (nuevaDist < distancias[vuelo.Destino])
                    {
                        cola.Remove((distancias[vuelo.Destino], vuelo.Destino));
                        distancias[vuelo.Destino] = nuevaDist;
                        padres[vuelo.Destino] = ciudadActual;
                        cola.Add((nuevaDist, vuelo.Destino));
                    }
                }
            }

            if (distancias[destino] == int.MaxValue)
                return (int.MaxValue, null);

            var ruta = new List<string>();
            string actual = destino;
            while (actual != null)
            {
                ruta.Insert(0, actual);
                actual = padres[actual];
            }

            return (distancias[destino], ruta);
        }

        public void MostrarEstadisticas()
        {
            int numCiudades = adyacencias.Count;
            int numRutas = 0;
            foreach (var vuelos in adyacencias.Values)
            {
                numRutas += vuelos.Count;
            }
            numRutas /= 2;

            string ciudadMasConectada = "";
            int maxConexiones = 0;
            foreach (var ciudad in adyacencias)
            {
                if (ciudad.Value.Count > maxConexiones)
                {
                    maxConexiones = ciudad.Value.Count;
                    ciudadMasConectada = ciudad.Key;
                }
            }

            double densidad = numCiudades > 1 ? (2.0 * numRutas) / (numCiudades * (numCiudades - 1)) : 0;

            var precios = new List<int>();
            foreach (var origen in adyacencias)
            {
                foreach (var vuelo in origen.Value)
                {
                    if (string.Compare(origen.Key, vuelo.Destino) < 0)
                    {
                        precios.Add(vuelo.Precio);
                    }
                }
            }

            Console.WriteLine($"\n  Número de ciudades: {numCiudades}");
            Console.WriteLine($"  Número de rutas: {numRutas}");
            Console.WriteLine($"  Ciudad más conectada: {ciudadMasConectada} ({maxConexiones} conexiones)");
            Console.WriteLine($"  Densidad del grafo: {densidad:F2}");
            
            if (precios.Count > 0)
            {
                Console.WriteLine($"  Precio promedio de vuelos: ${precios.Average():F2}");
                Console.WriteLine($"  Vuelo más barato: ${precios.Min()}");
                Console.WriteLine($"  Vuelo más caro: ${precios.Max()}");
            }
        }
    }

    class Program
    {
        static void CrearArchivoVuelos()
        {
            if (!File.Exists("vuelos.txt"))
            {
                string[] lineas = {
                    "Quito,Guayaquil,80",
                    "Quito,Cuenca,120",
                    "Guayaquil,Cuenca,90",
                    "Guayaquil,Manta,70",
                    "Cuenca,Loja,110",
                    "Loja,Quito,200",
                    "Manta,Quito,150",
                    "Guayaquil,Quito,80",
                    "Cuenca,Guayaquil,90"
                };
                File.WriteAllLines("vuelos.txt", lineas);
                Console.WriteLine("✓ Archivo 'vuelos.txt' creado correctamente");
            }
            else
            {
                Console.WriteLine("✓ Archivo 'vuelos.txt' ya existe");
            }
        }

        static GrafoVuelos CargarGrafo(string archivo)
        {
            var grafo = new GrafoVuelos();
            
            try
            {
                string[] lineas = File.ReadAllLines(archivo);
                foreach (var linea in lineas)
                {
                    if (!string.IsNullOrWhiteSpace(linea))
                    {
                        var partes = linea.Split(',');
                        if (partes.Length == 3)
                        {
                            string origen = partes[0].Trim();
                            string destino = partes[1].Trim();
                            int precio = int.Parse(partes[2].Trim());
                            grafo.AgregarVuelo(origen, destino, precio);
                        }
                    }
                }
                Console.WriteLine("✓ Datos cargados correctamente");
                return grafo;
            }
            catch (FileNotFoundException)
            {
                Console.WriteLine("✗ Error: No se encontró el archivo vuelos.txt");
                return null;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Error al cargar datos: {ex.Message}");
                return null;
            }
        }

        static void MostrarRutas(GrafoVuelos grafo)
        {
            Console.WriteLine("\n" + new string('=', 50));
            Console.WriteLine("RUTAS DIRECTAS DISPONIBLES");
            Console.WriteLine(new string('=', 50));
            
            var rutasMostradas = new HashSet<(string, string)>();
            var ciudades = grafo.ObtenerCiudades();
            ciudades.Sort();
            
            foreach (var origen in ciudades)
            {
                var vuelos = grafo.ObtenerVuelos(origen);
                foreach (var vuelo in vuelos.OrderBy(v => v.Destino))
                {
                    if (!rutasMostradas.Contains((origen, vuelo.Destino)) && 
                        !rutasMostradas.Contains((vuelo.Destino, origen)))
                    {
                        Console.WriteLine($"  {origen} → {vuelo.Destino} : ${vuelo.Precio}");
                        rutasMostradas.Add((origen, vuelo.Destino));
                    }
                }
            }
            
            Console.WriteLine($"\nTotal de ciudades: {ciudades.Count}");
            Console.WriteLine($"Total de rutas directas: {rutasMostradas.Count}");
        }

        static void MostrarCiudades(GrafoVuelos grafo)
        {
            Console.WriteLine("\n" + new string('=', 50));
            Console.WriteLine("CIUDADES DISPONIBLES");
            Console.WriteLine(new string('=', 50));
            
            var ciudades = grafo.ObtenerCiudades();
            ciudades.Sort();
            
            foreach (var ciudad in ciudades)
            {
                int conexiones = grafo.ObtenerVuelos(ciudad).Count;
                Console.WriteLine($"  • {ciudad} ({conexiones} vuelo(s) directo(s))");
            }
        }

        static void AnalizarComplejidad()
        {
            Console.WriteLine("\n" + new string('=', 50));
            Console.WriteLine("ANÁLISIS DE COMPLEJIDAD");
            Console.WriteLine(new string('=', 50));
            Console.WriteLine(@"
    ESTRUCTURA UTILIZADA: GRAFO CON LISTA DE ADYACENCIA
    
    COMPLEJIDAD TEMPORAL:
    • Carga de datos: O(R) donde R = número de rutas
    • Dijkstra (búsqueda más barata): O((C + R) log C)
      - C = número de ciudades
      - R = número de rutas
    • Mostrar rutas: O(R)
    
    COMPLEJIDAD ESPACIAL:
    • Almacenamiento del grafo: O(C + R)
    • Cola de prioridad (SortedSet): O(C)
    
    VENTAJAS:
    ✓ Eficiente para encontrar rutas óptimas
    ✓ Escala bien con muchas ciudades
    ✓ Fácil de modificar y extender
    
    DESVENTAJAS:
    ✗ No considera tiempos de vuelo ni escalas
    ✗ Asume vuelos bidireccionales al mismo precio
    ");
        }

        static void Main(string[] args)
        {
            Console.WriteLine(new string('=', 50));
            Console.WriteLine("   SISTEMA DE VUELOS BARATOS");
            Console.WriteLine("   ESTRUCTURA DE DATOS - GRAFOS");
            Console.WriteLine(new string('=', 50));
            
            CrearArchivoVuelos();
            
            var grafo = CargarGrafo("vuelos.txt");
            if (grafo == null)
            {
                Console.WriteLine("Presione cualquier tecla para salir...");
                Console.ReadKey();
                return;
            }
            
            while (true)
            {
                Console.WriteLine("\n" + new string('=', 50));
                Console.WriteLine("MENÚ PRINCIPAL");
                Console.WriteLine(new string('=', 50));
                Console.WriteLine("1. ✈ Mostrar todas las rutas");
                Console.WriteLine("2. 🏙 Mostrar ciudades disponibles");
                Console.WriteLine("3. 🔍 Buscar vuelo más barato");
                Console.WriteLine("4. 📊 Ver estadísticas del grafo");
                Console.WriteLine("5. ⏱ Análisis de complejidad");
                Console.WriteLine("6. ❌ Salir");
                Console.WriteLine(new string('-', 50));
                
                Console.Write("Seleccione una opción (1-6): ");
                string opcion = Console.ReadLine();
                
                switch (opcion)
                {
                    case "1":
                        MostrarRutas(grafo);
                        break;
                    case "2":
                        MostrarCiudades(grafo);
                        break;
                    case "3":
                        Console.WriteLine("\n" + new string('=', 50));
                        Console.WriteLine("BUSCAR VUELO MÁS BARATO");
                        Console.WriteLine(new string('=', 50));
                        MostrarCiudades(grafo);
                        Console.WriteLine(new string('-', 50));
                        
                        Console.Write("Ciudad de origen: ");
                        string origen = Console.ReadLine();
                        origen = char.ToUpper(origen[0]) + origen.Substring(1).ToLower();
                        
                        Console.Write("Ciudad de destino: ");
                        string destino = Console.ReadLine();
                        destino = char.ToUpper(destino[0]) + destino.Substring(1).ToLower();
                        
                        var ciudades = grafo.ObtenerCiudades();
                        if (!ciudades.Contains(origen))
                        {
                            Console.WriteLine($"\n✗ Error: '{origen}' no existe en la base de datos");
                        }
                        else if (!ciudades.Contains(destino))
                        {
                            Console.WriteLine($"\n✗ Error: '{destino}' no existe en la base de datos");
                        }
                        else
                        {
                            var (costo, ruta) = grafo.VueloMasBarato(origen, destino);
                            if (costo == int.MaxValue)
                            {
                                Console.WriteLine($"\n✗ No hay ruta disponible entre {origen} y {destino}");
                            }
                            else
                            {
                                Console.WriteLine($"\n✓ MEJOR RUTA ENCONTRADA:");
                                Console.WriteLine($"  Ruta: {string.Join(" → ", ruta)}");
                                Console.WriteLine($"  Costo total: ${costo}");
                                Console.WriteLine($"  Número de escalas: {ruta.Count - 2}");
                            }
                        }
                        break;
                    case "4":
                        grafo.MostrarEstadisticas();
                        break;
                    case "5":
                        AnalizarComplejidad();
                        break;
                    case "6":
                        Console.WriteLine("\n✓ Gracias por usar el Sistema de Vuelos Baratos");
                        Console.WriteLine("  ¡Hasta luego!");
                        return;
                    default:
                        Console.WriteLine("\n✗ Opción no válida. Por favor seleccione 1-6");
                        break;
                }
                
                Console.Write("\nPresione Enter para continuar...");
                Console.ReadLine();
            }
        }
    }
}