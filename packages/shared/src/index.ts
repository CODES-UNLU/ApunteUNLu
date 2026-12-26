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
  carrerasCursadas: string[];
  centros: CentroDelUsuario[];
  invitacionesPendientes: number;
}

export type Cargo = 'presidencia' | 'vicepresidencia' | 'miembro';

/** Centro activo del que es parte el usuario (`CentroDelUsuarioDto`). */
export interface CentroDelUsuario {
  id: string;
  nombre: string;
  cargo: Cargo;
}

/** Respuesta de `GET /api/carreras` y `GET /api/carreras/todas` (`CarreraDto`). */
export interface CarreraListada {
  id: string;
  nombre: string;
  corto: string;
  tipo: string;
  activa: boolean;
  /** Centros activos a cargo. Con al menos uno, la carrera está abierta. */
  centros: CentroACargo[];
}

/** Centro a cargo de una carrera (`CentroACargoDto`). */
export interface CentroACargo {
  nombre: string;
  /** La representa en todas las sedes donde se dicta. Si no, sólo en `sedes`. */
  todasLasSedes: boolean;
  sedes: string[];
}

/** Respuesta de `GET /api/centros` (`CentroDto`). */
export interface CentroAfiliado {
  id: string;
  nombre: string;
  carreras: string[];
  todasLasSedes: boolean;
  sedes: string[];
}

/** Respuesta de `GET /api/centros/todos` (`CentroAdministradoDto`). */
export interface CentroAdministrado {
  id: string;
  nombre: string;
  activo: boolean;
  todasLasSedes: boolean;
  sedeIds: string[];
  carreraIds: string[];
}

/** Respuesta de `GET /api/centros/{id}/miembros` (`MiembroDto`). */
export interface Miembro {
  usuarioId: string;
  email: string;
  cargo: Cargo;
  /** Todavía no aceptó la invitación. */
  pendiente: boolean;
}

/** Respuesta de `GET /api/invitaciones` (`InvitacionDto`). */
export interface Invitacion {
  centroId: string;
  centro: string;
  cargo: Cargo;
  creadaEn: string;
}

/** Respuesta de `GET /api/sedes` (`SedeDto`). */
export interface Sede {
  id: string;
  nombre: string;
  direccion: string;
  activa: boolean;
}
