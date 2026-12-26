import FileText from '@lucide/astro/icons/file-text';
import GraduationCap from '@lucide/astro/icons/graduation-cap';
import Pencil from '@lucide/astro/icons/pencil';

/** Tipos de material. El `id` se usa en los enlaces, por ejemplo /carreras/sistemas/11271#parciales. */
export const tipos = [
	{
		id: 'apuntes',
		titulo: 'Apuntes',
		icono: FileText,
		descripcion: 'Resúmenes y notas de clase para repasar cada tema a tu ritmo.',
		vacio: 'Todavía no hay apuntes de esta materia.',
	},
	{
		id: 'parciales',
		titulo: 'Parciales',
		icono: Pencil,
		descripcion: 'Exámenes anteriores, resueltos o tomados, para practicar antes de la fecha.',
		vacio: 'Todavía no hay parciales de esta materia.',
	},
	{
		id: 'finales',
		titulo: 'Finales',
		icono: GraduationCap,
		descripcion: 'Material para preparar la mesa de examen final de cada materia.',
		vacio: 'Todavía no hay finales de esta materia.',
	},
] as const;
