// Data/AccesoDentista.cs — Rol Dentista (2026-12-03).
// El usuario Dentista ve solo sus citas: los controladores leen el
// DentistaId del token (claim "DentistaId", puesto en el login) y
// filtran con él.
//
// FiltroDentistaId devuelve:
//   null  — Admin o Recepcionista: sin filtro, ven todo.
//   id    — Dentista: solo las citas de ese dentista.
//   -1    — Dentista sin claim en el token (sesión de antes de este
//           cambio): no ve ninguna cita, en vez de verlas todas.

using System.Security.Claims;

namespace ConsultorioDental.Api.Data;

public static class AccesoDentista
{
    public static int? FiltroDentistaId(ClaimsPrincipal usuario)
    {
        if (!usuario.IsInRole("Dentista"))
            return null;

        var claim = usuario.FindFirst("DentistaId")?.Value;
        return int.TryParse(claim, out var id) ? id : -1;
    }
}
