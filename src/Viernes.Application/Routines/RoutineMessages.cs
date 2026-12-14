using Viernes.Core.Routines;

namespace Viernes.Application.Routines;

/// <summary>
/// Spanish texts of the routine tools.
/// </summary>
public static class RoutineMessages
{
    public const string NothingToSave =
        "Aún no hice nada que pueda guardar. Pídeme primero las acciones y luego dime que las guarde como rutina.";
    public const string NoName = "Dime qué nombre quieres darle a la rutina.";
    public const string NoRoutines = "Aún no tengo rutinas. Pídeme unas acciones y luego dime «guarda esto como» y un nombre.";
    public const string Damaged = "Esa rutina tiene pasos que ya no puedo hacer. Bórrala y vuelve a enseñármela.";

    public static string Full => $"Ya tengo {RoutineBook.MaxRoutines} rutinas. Borra alguna antes de guardar otra.";

    public static string SaveQuestion(string name, IEnumerable<string> steps, bool replacing) =>
        (replacing ? $"Ya existe la rutina «{name}». ¿La reemplazo por: " : $"¿Guardo la rutina «{name}» con: ")
        + string.Join(", ", steps) + "?";

    public static string Saved(string name) => $"Guardé la rutina «{name}». Dime «ejecuta {name}» cuando quieras repetirla.";

    public static string Running(string name) => $"Rutina «{name}».";

    public static string Unknown(string name, IReadOnlyList<Routine> known) =>
        known.Count == 0
            ? $"No conozco la rutina «{name}». Aún no tengo ninguna guardada."
            : $"No conozco la rutina «{name}». Tengo: {string.Join(", ", known.Select(routine => routine.Name))}.";

    public static string List(IReadOnlyList<Routine> routines) =>
        "Sé estas rutinas: " + string.Join(", ", routines.Select(routine => $"{routine.Name} ({Steps(routine.Steps.Count)})")) + ".";

    public static string DeleteQuestion(string name) => $"¿Borro la rutina «{name}»?";

    public static string Deleted(string name) => $"Borré la rutina «{name}».";

    private static string Steps(int count) => count == 1 ? "1 paso" : $"{count} pasos";
}
