// Tipos de las respuestas de la API. Cada uno refleja un DTO de apps/api/DTOs.

/** Respuesta de `GET /api/estado` (`EstadoDto`). */
export interface Estado {
  estado: string;
}

/** Respuesta de `GET /api/auth/me` (`UsuarioActualDto`). */
export interface UsuarioActual {
  id: string;
  email: string;
  roles: string[];
  carrerasAdministradas: string[];
}
