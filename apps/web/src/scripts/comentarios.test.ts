import { expect, test } from 'bun:test';
import { strFromU8, strToU8, unzipSync, zipSync } from 'fflate';
import { quitarComentarios } from './comentarios';

test('quita los comentarios de un Word y a quienes los hicieron', () => {
	const documento =
		'<w:p><w:commentRangeStart w:id="0"/><w:r><w:t>Texto</w:t></w:r><w:commentRangeEnd w:id="0"/>' +
		'<w:r><w:commentReference w:id="0"/></w:r></w:p>';
	const limpio = unzipSync(
		quitarComentarios(
			zipSync({
				'word/document.xml': strToU8(documento),
				'word/comments.xml': strToU8('<w:comment w:author="SECRETO"/>'),
				'word/commentsExtended.xml': strToU8('SECRETO'),
				'word/people.xml': strToU8('SECRETO'),
			}),
		),
	);

	expect(Object.keys(limpio)).toEqual(['word/document.xml']);
	expect(strFromU8(limpio['word/document.xml'])).toBe('<w:p><w:r><w:t>Texto</w:t></w:r><w:r></w:r></w:p>');
});

test('quita los comentarios de un PowerPoint sin tocar las diapositivas', () => {
	const limpio = unzipSync(
		quitarComentarios(
			zipSync({
				'ppt/slides/slide1.xml': strToU8('<p:sld/>'),
				'ppt/comments/comment1.xml': strToU8('SECRETO'),
				'ppt/commentAuthors.xml': strToU8('SECRETO'),
			}),
		),
	);

	expect(Object.keys(limpio)).toEqual(['ppt/slides/slide1.xml']);
});
