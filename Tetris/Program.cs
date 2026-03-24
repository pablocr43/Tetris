using System;
using System.Collections.Generic;
using System.Threading;

class Tetris
{
    // Tablero de juego: 10 columnas x 20 filas (más 2 filas ocultas arriba)
    const int ANCHO = 10;
    const int ALTO = 22;
    const int ALTO_VISIBLE = 20;

    static int[,] tablero = new int[ALTO, ANCHO];
    static int puntuacion = 0;
    static int lineas = 0;
    static int nivel = 1;
    static bool gameOver = false;
    static bool pausa = false;

    // Pieza actual
    static int[,] piezaActual;
    static int piezaX, piezaY;
    static int tipoPiezaActual;
    static ConsoleColor colorPiezaActual;

    // Siguiente pieza
    static int[,] siguientePieza;
    static int tipoSiguientePieza;
    static ConsoleColor colorSiguientePieza;

    // Colores para cada tipo de pieza
    static ConsoleColor[] colores = new ConsoleColor[]
    {
        ConsoleColor.Cyan,      // I
        ConsoleColor.Yellow,    // O
        ConsoleColor.Magenta,   // T
        ConsoleColor.Green,     // S
        ConsoleColor.Red,       // Z
        ConsoleColor.Blue,      // J
        ConsoleColor.DarkYellow // L
    };

    // Definición de las 7 piezas tetrominós (matrices 4x4)
    static int[][,] piezas = new int[][,]
    {
        // I (Cyan)
        new int[,] {
            {0,0,0,0},
            {1,1,1,1},
            {0,0,0,0},
            {0,0,0,0}
        },
        // O (Yellow)
        new int[,] {
            {0,0,0,0},
            {0,1,1,0},
            {0,1,1,0},
            {0,0,0,0}
        },
        // T (Magenta)
        new int[,] {
            {0,0,0,0},
            {1,1,1,0},
            {0,1,0,0},
            {0,0,0,0}
        },
        // S (Green)
        new int[,] {
            {0,0,0,0},
            {0,1,1,0},
            {1,1,0,0},
            {0,0,0,0}
        },
        // Z (Red)
        new int[,] {
            {0,0,0,0},
            {1,1,0,0},
            {0,1,1,0},
            {0,0,0,0}
        },
        // J (Blue)
        new int[,] {
            {0,0,0,0},
            {1,0,0,0},
            {1,1,1,0},
            {0,0,0,0}
        },
        // L (DarkYellow)
        new int[,] {
            {0,0,0,0},
            {0,0,1,0},
            {1,1,1,0},
            {0,0,0,0}
        }
    };

    static Random random = new Random();

    static void Main(string[] args)
    {
        Console.CursorVisible = false;
        Console.SetWindowSize(50, 26);
        Console.SetBufferSize(50, 26);

        InicializarJuego();

        DateTime ultimaCaida = DateTime.Now;
        int velocidad = Math.Max(50, 1000 - (nivel - 1) * 100);

        while (!gameOver)
        {
            ProcesarInput();

            if (!pausa)
            {
                // Caída automática
                if ((DateTime.Now - ultimaCaida).TotalMilliseconds > velocidad)
                {
                    if (!MoverPieza(0, 1))
                    {
                        FijarPieza();
                        LimpiarLineas();
                        NuevaPieza();
                    }
                    ultimaCaida = DateTime.Now;
                }
            }

            Dibujar();

            // Control de FPS (~60 FPS para input responsivo)
            Thread.Sleep(16);
        }

        PantallaGameOver();
    }

    static void InicializarJuego()
    {
        // Limpiar tablero
        for (int y = 0; y < ALTO; y++)
            for (int x = 0; x < ANCHO; x++)
                tablero[y, x] = 0;

        puntuacion = 0;
        lineas = 0;
        nivel = 1;
        gameOver = false;
        pausa = false;

        // Generar primera y siguiente pieza
        tipoSiguientePieza = random.Next(7);
        colorSiguientePieza = colores[tipoSiguientePieza];
        siguientePieza = CopiarPieza(piezas[tipoSiguientePieza]);

        NuevaPieza();
    }

    static int[,] CopiarPieza(int[,] original)
    {
        int[,] copia = new int[4, 4];
        for (int y = 0; y < 4; y++)
            for (int x = 0; x < 4; x++)
                copia[y, x] = original[y, x];
        return copia;
    }

    static void NuevaPieza()
    {
        // La siguiente pieza se convierte en la actual
        piezaActual = siguientePieza;
        tipoPiezaActual = tipoSiguientePieza;
        colorPiezaActual = colorSiguientePieza;

        // Generar nueva siguiente pieza
        tipoSiguientePieza = random.Next(7);
        colorSiguientePieza = colores[tipoSiguientePieza];
        siguientePieza = CopiarPieza(piezas[tipoSiguientePieza]);

        // Posición inicial (centrada arriba)
        piezaX = ANCHO / 2 - 2;
        piezaY = 0;

        // Verificar game over (colisión inmediata)
        if (!PosicionValida(piezaX, piezaY, piezaActual))
        {
            gameOver = true;
        }
    }

    static void ProcesarInput()
    {
        if (Console.KeyAvailable)
        {
            ConsoleKeyInfo tecla = Console.ReadKey(true);

            if (pausa && tecla.Key != ConsoleKey.P && tecla.Key != ConsoleKey.Escape)
                return;

            switch (tecla.Key)
            {
                case ConsoleKey.LeftArrow:
                    if (!pausa) MoverPieza(-1, 0);
                    break;
                case ConsoleKey.RightArrow:
                    if (!pausa) MoverPieza(1, 0);
                    break;
                case ConsoleKey.DownArrow:
                    if (!pausa)
                    {
                        if (MoverPieza(0, 1))
                            puntuacion += 1; // Soft drop
                    }
                    break;
                case ConsoleKey.UpArrow:
                case ConsoleKey.X:
                    if (!pausa) RotarPieza(1); // Rotar derecha
                    break;
                case ConsoleKey.Z:
                    if (!pausa) RotarPieza(-1); // Rotar izquierda
                    break;
                case ConsoleKey.Spacebar:
                    if (!pausa) HardDrop();
                    break;
                case ConsoleKey.P:
                    pausa = !pausa;
                    break;
                case ConsoleKey.Escape:
                    gameOver = true;
                    break;
                case ConsoleKey.R:
                    if (gameOver)
                    {
                        gameOver = false;
                        InicializarJuego();
                        Main(null);
                        return;
                    }
                    break;
                case ConsoleKey.C:
                    if (!pausa) GuardarPieza();
                    break;
            }
        }
    }

    static bool MoverPieza(int dx, int dy)
    {
        if (PosicionValida(piezaX + dx, piezaY + dy, piezaActual))
        {
            piezaX += dx;
            piezaY += dy;
            return true;
        }
        return false;
    }

    static void RotarPieza(int direccion)
    {
        int[,] rotada = new int[4, 4];

        // Rotar matriz 4x4
        if (direccion == 1) // Sentido horario
        {
            for (int y = 0; y < 4; y++)
                for (int x = 0; x < 4; x++)
                    rotada[x, 3 - y] = piezaActual[y, x];
        }
        else // Sentido antihorario
        {
            for (int y = 0; y < 4; y++)
                for (int x = 0; x < 4; x++)
                    rotada[3 - x, y] = piezaActual[y, x];
        }

        // Wall kick (intentar mover si la rotación causa colisión)
        int[] kicks = { 0, -1, 1, -2, 2 };
        foreach (int kick in kicks)
        {
            if (PosicionValida(piezaX + kick, piezaY, rotada))
            {
                piezaX += kick;
                piezaActual = rotada;
                return;
            }
        }
    }

    static void HardDrop()
    {
        int distancia = 0;
        while (MoverPieza(0, 1))
        {
            distancia++;
        }
        puntuacion += distancia * 2; // Hard drop bonus
        FijarPieza();
        LimpiarLineas();
        NuevaPieza();
    }

    static void GuardarPieza()
    {
        // Implementación básica de hold piece
        // Por simplicidad, solo intercambiamos con la siguiente
        var tempPieza = piezaActual;
        var tempTipo = tipoPiezaActual;
        var tempColor = colorPiezaActual;

        piezaActual = siguientePieza;
        tipoPiezaActual = tipoSiguientePieza;
        colorPiezaActual = colorSiguientePieza;

        siguientePieza = tempPieza;
        tipoSiguientePieza = tempTipo;
        colorSiguientePieza = tempColor;

        piezaX = ANCHO / 2 - 2;
        piezaY = 0;
    }

    static bool PosicionValida(int x, int y, int[,] pieza)
    {
        for (int py = 0; py < 4; py++)
        {
            for (int px = 0; px < 4; px++)
            {
                if (pieza[py, px] != 0)
                {
                    int nuevoX = x + px;
                    int nuevoY = y + py;

                    // Fuera de límites horizontales
                    if (nuevoX < 0 || nuevoX >= ANCHO)
                        return false;

                    // Debajo del tablero
                    if (nuevoY >= ALTO)
                        return false;

                    // Colisión con piezas fijas (solo si está dentro del tablero)
                    if (nuevoY >= 0 && tablero[nuevoY, nuevoX] != 0)
                        return false;
                }
            }
        }
        return true;
    }

    static void FijarPieza()
    {
        for (int y = 0; y < 4; y++)
        {
            for (int x = 0; x < 4; x++)
            {
                if (piezaActual[y, x] != 0)
                {
                    int tableroX = piezaX + x;
                    int tableroY = piezaY + y;

                    if (tableroY >= 0 && tableroY < ALTO && tableroX >= 0 && tableroX < ANCHO)
                    {
                        tablero[tableroY, tableroX] = tipoPiezaActual + 1; // +1 para evitar 0
                    }
                }
            }
        }
    }

    static void LimpiarLineas()
    {
        int lineasLimpiadas = 0;

        for (int y = ALTO - 1; y >= 0; y--)
        {
            bool lineaCompleta = true;
            for (int x = 0; x < ANCHO; x++)
            {
                if (tablero[y, x] == 0)
                {
                    lineaCompleta = false;
                    break;
                }
            }

            if (lineaCompleta)
            {
                // Eliminar línea
                for (int y2 = y; y2 > 0; y2--)
                {
                    for (int x = 0; x < ANCHO; x++)
                    {
                        tablero[y2, x] = tablero[y2 - 1, x];
                    }
                }

                // Limpiar primera línea
                for (int x = 0; x < ANCHO; x++)
                    tablero[0, x] = 0;

                lineasLimpiadas++;
                y++; // Revisar la misma línea otra vez
            }
        }

        // Puntuación
        switch (lineasLimpiadas)
        {
            case 1: puntuacion += 100 * nivel; break;
            case 2: puntuacion += 300 * nivel; break;
            case 3: puntuacion += 500 * nivel; break;
            case 4: puntuacion += 800 * nivel; break; // Tetris!
        }

        lineas += lineasLimpiadas;
        nivel = Math.Min(15, 1 + lineas / 10);
    }

    static void Dibujar()
    {
        Console.SetCursorPosition(0, 0);

        // Marco superior - Línea 1
        Console.ForegroundColor = ConsoleColor.White;
        Console.WriteLine("╔══════════╦══════════════════════════════════╗");

        // Línea 2 - Título y score
        Console.Write("║  ");
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.Write("TETRIS");
        Console.ForegroundColor = ConsoleColor.White;
        Console.Write($"  ║  Score: {puntuacion,6}  Lines: {lineas,3} ║");
        Console.WriteLine();

        // Línea 3 - Nivel y controles
        Console.Write($"║  Nivel {nivel,2}  ║  [P]Pause [C]Hold [ESC]Exit    ║");
        Console.WriteLine();

        // Línea 4 - Separador
        Console.WriteLine("╠══════════╬══════════════════════════════════╣");

        // Área de juego - 20 líneas visibles (filas 2-21 del tablero)
        for (int y = 2; y < ALTO; y++)
        {
            // Preview de siguiente pieza (filas 3-6) o espacio vacío
            if (y >= 3 && y <= 6)
            {
                int previewY = y - 3;
                Console.Write("║ ");

                // Dibujar preview de 4x4
                for (int px = 0; px < 4; px++)
                {
                    if (previewY < 4 && siguientePieza[previewY, px] != 0)
                    {
                        Console.ForegroundColor = colorSiguientePieza;
                        Console.Write("[]");
                    }
                    else
                    {
                        Console.Write("  ");
                    }
                }
                Console.Write("  ║"); // 2 espacios de padding + borde
            }
            else if (y == 2)
            {
                // Etiqueta NEXT
                Console.ForegroundColor = ConsoleColor.Gray;
                Console.Write("║ NEXT     ║"); // 9 caracteres exactos
                Console.ForegroundColor = ConsoleColor.White;
            }
            else
            {
                // Espacio vacío en panel lateral
                Console.Write("║          ║"); // 10 espacios + borde
            }

            // Tablero principal (20 caracteres: 10 celdas × 2 caracteres "[]" o " .")
            for (int x = 0; x < ANCHO; x++)
            {
                DibujarCelda(x, y);
            }

            // Borde derecho
            Console.ForegroundColor = ConsoleColor.White;
            Console.WriteLine("║");
        }

        // Marco inferior
        Console.WriteLine("╚══════════╩══════════════════════════════════╝");

        // Instrucciones
        Console.ForegroundColor = ConsoleColor.Gray;
        Console.WriteLine("[←][→]Move  [↓]SoftDrop  [↑/X]Rotate  [Z]Rotate↺");
        Console.WriteLine("[Space]HardDrop  [P]Pause  [C]Hold  [R]Retry");

        if (pausa)
        {
            Console.SetCursorPosition(15, 12);
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.Write("╔══════════════╗");
            Console.SetCursorPosition(15, 13);
            Console.Write("║   P A U S A   ║");
            Console.SetCursorPosition(15, 14);
            Console.Write("╚══════════════╝");
        }
    }

    static void DibujarCelda(int x, int y)
    {
        // Verificar si la pieza actual está aquí
        bool esPiezaActual = false;
        int px = x - piezaX;
        int py = y - piezaY;

        if (px >= 0 && px < 4 && py >= 0 && py < 4)
        {
            if (piezaActual[py, px] != 0)
                esPiezaActual = true;
        }

        if (esPiezaActual)
        {
            Console.ForegroundColor = colorPiezaActual;
            Console.Write("[]");
        }
        else if (tablero[y, x] != 0)
        {
            int tipo = tablero[y, x] - 1;
            Console.ForegroundColor = colores[tipo];
            Console.Write("[]");
        }
        else
        {
            Console.Write(" .");
        }
    }

    static void PantallaGameOver()
    {
        Console.Clear();

        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine(@"
    ╔══════════════════════════════════════════════════╗
    ║                                                  ║
    ║              G A M E   O V E R                   ║
    ║                                                  ║");

        Console.ForegroundColor = ConsoleColor.White;
        Console.WriteLine($"    ║                                                  ║");
        Console.WriteLine($"    ║           Final Score: {puntuacion,6}                    ║");
        Console.WriteLine($"    ║           Lines Cleared: {lineas,3}                     ║");
        Console.WriteLine($"    ║           Level Reached: {nivel,2}                    ║");
        Console.WriteLine($"    ║                                                  ║");

        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine(@"    ║                                                  ║
    ║         Press R to play again                    ║
    ║         Press ESC to exit                          ║
    ║                                                  ║
    ╚══════════════════════════════════════════════════╝");

        Console.ResetColor();

        while (true)
        {
            var key = Console.ReadKey(true);
            if (key.Key == ConsoleKey.R)
            {
                gameOver = false;
                InicializarJuego();
                Main(null);
                return;
            }
            else if (key.Key == ConsoleKey.Escape)
            {
                return;
            }
        }
    }
}