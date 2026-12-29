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
  /** Plan de cada carrera que cursa, por identificador. Sólo de las que lo indicó. */
  planesCursados: Record<string, string>;
  centros: CentroDelUsuario[];
  invitacionesPendientes: number;
  /** Decisiones sobre lo que subió y archivos que pidió, que todavía no vio. */
  avisosMaterial: number;
  /** Materiales archivados que alguien pidió. Sólo para la administración general. */
  pedidosDeArchivos: number;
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
  /** Planes cargados, primero el vigente (`PlanListadoDto`). */
  planes: { numero: string; vigente: boolean }[];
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

/** Respuesta de `GET /api/carreras/{id}/planes` (`PlanDto`). Es también el formato del JSON que se carga desde el panel. */
export interface Plan {
  plan: string;
  /** El que cursan los ingresantes. */
  vigente: boolean;
  /** Plan del que vienen las equivalencias. */
  planAnterior: string | null;
  fuente: string | null;
  materias: MateriaDePlan[];
}

/** Materia dentro de un plan (`MateriaPlanDto`). */
export interface MateriaDePlan {
  codigo: string;
  nombre: string;
  /** `null` si el plan no le fija un año, como la tesina. */
  anio: number | null;
  /** Contado desde el inicio de la carrera. `null` si no tiene uno fijo o es anual. */
  cuatrimestre: number | null;
  horasSemanales: number | null;
  horasTotales: number | null;
  correlativas: string[];
  /** Condición que no es una materia puntual. */
  requisito: string | null;
  /** El código es nuestro, no de la UNLu, y no se muestra. */
  codigoInterno: boolean;
  /** Materias del plan anterior que, todas juntas, dan por aprobada esta. Nunca al revés. */
  equivalencias: string[];
  /** Alternativas de planes más viejos o casos que se evalúan aparte. */
  aclaracionEquivalencias: string | null;
  /** Nombre de un ícono de Lucide, como `database`. */
  icono: string | null;
}

/** Respuesta de `GET /api/material/cantidades`: material publicado por código de materia, sin las que no tienen. */
export type CantidadesMaterial = Record<string, number>;

export type TipoMaterial = 'apuntes' | 'parciales' | 'finales';
export type EstadoMaterial = 'pendiente' | 'aprobado' | 'rechazado';

/** Respuesta de `GET /api/material` (`MaterialDto`). */
export interface MaterialPublicado {
  id: string;
  tipo: TipoMaterial;
  titulo: string;
  anio: number | null;
  /** Agrupación opcional dentro de su tipo, como «Cap 1» o «Resúmenes». */
  carpeta: string | null;
  paginas: number;
  /** En bytes. */
  tamano: number;
  /** Plan que eligió quien lo subió. Puede ser otro si el material viene de una equivalencia. */
  planNumero: string;
  /** Puede ser el de una materia equivalente a la que se consultó. */
  materiaCodigo: string;
  /** Sólo se puede abrir la primera página. El resto hay que pedirlo. */
  archivado: boolean;
  /** El usuario ya lo pidió. */
  pedido: boolean;
  /** Cuántas veces se abrió, hasta una por persona y por día. */
  visitas: number;
  /** Enlace que vence a la imagen de la primera página. `null` si no tiene. */
  miniatura: string | null;
}

/** Respuesta de `GET /api/material/pedidos` (`PedidoArchivoDto`). */
export interface PedidoArchivo {
  id: string;
  /** Nombre con el que está guardado en el archivo. */
  archivo: string;
  carrera: string;
  materia: string | null;
  titulo: string;
  anio: number | null;
  paginas: number;
  /** En bytes. */
  tamano: number;
  cantidad: number;
  primerPedido: string;
}

/** Respuesta de `GET /api/material/pedidos/listos` (`PedidoListoDto`). */
export interface PedidoListo {
  id: string;
  titulo: string;
}

/** Respuesta de `GET /api/material/mios` (`AporteDto`). */
export interface Aporte {
  id: string;
  carrera: string;
  /** `null` si la materia ya no está en el plan. */
  materia: string | null;
  estado: EstadoMaterial;
  titulo: string | null;
  motivoRechazo: string | null;
  subidoEn: string;
  decididoEn: string | null;
  avisoVisto: boolean;
}

/** Respuesta de `GET /api/material/revision` (`MaterialEnRevisionDto`). */
export interface MaterialEnRevision {
  id: string;
  carreraId: string;
  carrera: string;
  planNumero: string;
  materiaCodigo: string;
  materia: string | null;
  paginas: number;
  /** En bytes. */
  tamano: number;
  subidoEn: string;
  estado: EstadoMaterial;
  tipo: TipoMaterial | null;
  /** Si está pendiente, el provisorio que puso quien lo subió. */
  titulo: string | null;
  anio: number | null;
  carpeta: string | null;
  motivoRechazo: string | null;
  decididoEn: string | null;
  /** Sólo lo recibe la administración general. */
  decididoPor: string | null;
  sePuedeRevertir: boolean;
  /** `false` si era un rechazo y el archivo ya se borró. */
  tieneArchivo: boolean;
  /** Está publicado sin miniatura y se la puede crear. */
  faltaMiniatura: boolean;
}

/** Quién decidió sobre un material (`RevisionRegistradaDto`). No dice quién lo subió. */
export interface RevisionRegistrada {
  id: string;
  estado: Exclude<EstadoMaterial, 'pendiente'>;
  tipo: TipoMaterial | null;
  titulo: string | null;
  anio: number | null;
  carpeta: string | null;
  planNumero: string;
  materiaCodigo: string;
  /** `null` si la materia ya no está en el plan. */
  materia: string | null;
  motivoRechazo: string | null;
  decididoEn: string;
  /** `null` si se borró la cuenta. */
  decididoPor: string | null;
  tieneArchivo: boolean;
}

/** Respuesta de `GET /api/material/registro` (`RegistroDto`). */
export interface Registro {
  /** Cuántas cumplen los filtros, contando las otras páginas. */
  total: number;
  revisiones: RevisionRegistrada[];
}

/** Respuesta de `GET /api/material/registro/carreras` (`CarreraConRegistroDto`). */
export interface CarreraConRegistro {
  id: string;
  nombre: string;
  revisores: { id: string; email: string }[];
}
