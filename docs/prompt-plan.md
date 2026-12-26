Convertí el plan de estudios de una carrera de la UNLu a un JSON. Al final de este mensaje pego el HTML (o el texto) de la página oficial del plan.

Respondé solo con el JSON, sin explicaciones ni bloque de código. Copiá los datos tal como están en la página: no inventes, no completes de memoria y no saltees materias. El único dato que elegís vos es "icono".

Formato:

{
  "plan": "17.14",
  "vigente": true,
  "planAnterior": "17.13",
  "fuente": "https://www.unlu.edu.ar/carg-sistemas.html",
  "materias": [
    {
      "codigo": "11274",
      "nombre": "Programación Estructurada",
      "anio": 1,
      "cuatrimestre": 2,
      "horasSemanales": 6,
      "horasTotales": 96,
      "correlativas": ["11271"],
      "requisito": null,
      "codigoInterno": false,
      "icono": "braces"
    }
  ]
}

Datos del plan:

- "plan": el número que figura en "Plan de Estudios", como texto.
- "vigente": true si es el plan actual de la carrera; false si la página es de un plan anterior.
- "planAnterior": el número que figura en "Plan Anterior", como texto. Si no figura, null. Si ese plan no se va a cargar, igual ponelo.
- "fuente": la dirección https de la página. Si no la sabés, null.

Datos de cada materia, en el mismo orden que la tabla y sumando todas las tablas del plan (por ejemplo, la del título intermedio y la de la licenciatura):

- "codigo": el código oficial, como texto y sin espacios. Si la fila no tiene código, inventá uno corto y único con letras y el número de plan, por ejemplo "OP1" u "AO-1714", y poné "codigoInterno": true. En todas las demás va false.
- "nombre": con sus tildes y sin las llamadas a notas del final, como "(7)", ni aclaraciones entre paréntesis.
- "cuatrimestre": número contado desde el inicio de la carrera, pasado de romanos: IV es 4. La tabla suele escribirlo una sola vez para varias filas: vale hasta que aparece el siguiente. Si es anual o la fila tiene un guion en esa columna, null.
- "anio": número. Si la página no lo dice, sale del cuatrimestre: 1 y 2 son el año 1, 3 y 4 el año 2, y así. Si la materia no tiene un año ni un cuatrimestre fijo (competencias, talleres de ingreso, tesina), null.
- "horasSemanales" y "horasTotales": números enteros. Si hay un guion o está vacío, null. Nunca 0.
- "correlativas": lista con los códigos que figuran en esa fila. Tienen que ser materias de este mismo plan. Si no tiene, [].
- "requisito": si la correlatividad no es un código sino una condición, como "IX cuatrimestre regular" o "Todas las actividades académicas", va acá como texto y no se traduce a códigos. Si remite a una nota, resumí lo que dice la nota. Si no hay, null.
- "icono": el nombre de un ícono de Lucide (https://lucide.dev/icons) que represente el tema de la materia, en minúsculas y con guiones, tal como figura ahí. Por ejemplo: "database" para bases de datos, "flask-conical" para química, "scale" para derecho, "languages" para idiomas, "sprout" para cultivos. Pensá en lo que se estudia y no en una palabra suelta del nombre. Tratá de no repetirlo entre materias distintas; las que son continuación (I y II) pueden compartirlo. Usá solo nombres que estés seguro de que existen hoy en Lucide, no los de otras bibliotecas ni nombres viejos. Si dudás, poné "book-open".

No agregues otros campos. En particular, no pongas "equivalencias" ni "aclaracionEquivalencias": esa información no está en la página.

Antes de responder, revisá que estén todas las filas de todas las tablas, que ningún código se repita que cada correlativa exista en el plan y que todas las materias tengan ícono.

Página del plan:

