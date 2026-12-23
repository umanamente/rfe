import { posix as path } from 'node:path';

/** Converts the mod's GLSL 450 stages to GLSL ES 3.00 without editing the originals. */
export const INSTANCES = 960;

const helpers = {
  bitCount: `int bitCount(uint x) {
    int n = 0;
    for (int i = 0; i < 32 && x != 0u; i++) { x &= x - 1u; n++; }
    return n;
}`,
  findLSB: 'int findLSB(uint x) { return x == 0u ? -1 : bitCount((x & (~x + 1u)) - 1u); }',
  findMSB: `int findMSB(uint x) {
    x |= x >> 1; x |= x >> 2; x |= x >> 4; x |= x >> 8; x |= x >> 16;
    return bitCount(x) - 1;
}`,
  unpackUnorm4x8: `vec4 unpackUnorm4x8(uint v) {
    return vec4(uvec4(v, v >> 8, v >> 16, v >> 24) & uvec4(255u)) / 255.;
}`,
};

/** Inlines includes. Returned sources match the numbers in #line, so a compiler error names the original file. */
export function expand(name, read) {
  const sources = [];
  const visit = (file, stack) => {
    if (stack.includes(file)) throw Error(`Include cycle: ${[...stack, file].join(' -> ')}`);
    const text = read(file);
    if (text === undefined) throw Error(`${stack.at(-1) ?? name}: include "${file}" was not found.`);
    let index = sources.indexOf(file);
    if (index < 0) index = sources.push(file) - 1;
    return text.replace(/^\uFEFF/, '').replaceAll('\r\n', '\n').split('\n').map((line, i) => {
      const include = /^\s*#include\s+"([^"]+)"/.exec(line);
      return include ? `#line 1 ${sources.length}\n${visit(include[1], [...stack, file])}\n#line ${i + 2} ${index}` : line;
    }).join('\n');
  };
  return { text: visit(name, []), sources };
}

export function convert(name, read) {
  const { text, sources } = expand(name, read);
  const vertex = name.endsWith('.vert.glsl');
  if (!/^#version 450\b/m.test(text)) throw Error(`${name}: expected GLSL 450.`);
  const bare = text.replace(/\/\/[^\n]*|\/\*[\s\S]*?\*\//g, '');
  const unsupported = [...new Set([...bare.matchAll(/\b(imageStore|imageLoad|image2D|shared|barrier|textureGather|dFdxFine|subpassLoad)\b/g)].map(m => m[1]))];
  if (unsupported.length) throw Error(`${name}: ${unsupported.join(', ')} has no WebGL 2 equivalent.`);
  let code = text.replace(/#version 450[^\n]*\n?/, '');
  const interfaces = reflect(code);
  // A read-only storage buffer of vec4 becomes a uniform block with a fixed length.
  code = code.replace(/layout\s*\(std430[^)]*\)\s*readonly\s+buffer\s+(\w+)\s*{\s*vec4\s+(\w+)\s*\[\s*\]\s*;\s*}/g,
    `layout(std140) uniform $1 { vec4 $2[${INSTANCES}]; }`);
  if (/\bbuffer\s+\w+\s*{/.test(code)) throw Error(`${name}: unsupported storage buffer layout.`);
  code = code.replaceAll('gl_InstanceIndex', 'gl_InstanceID').replaceAll('gl_VertexIndex', 'gl_VertexID')
    .replace(/layout\s*\((?:push_constant|set\s*=)[^)]*\)\s*uniform\s+(?=sampler)/g, 'uniform ')
    .replace(/layout\s*\((?:push_constant|set\s*=)[^)]*\)/g, 'layout(std140)')
    // Stages are matched by name in WebGL 2. Only attributes and fragment outputs keep their location.
    .replace(new RegExp(`layout\\s*\\(location\\s*=\\s*\\d+\\)\\s*(?=(?:(?:flat|smooth|centroid)\\s+)*${vertex ? 'out' : 'in'}\\s+)`, 'g'), '');
  // One location for each kind of vertex data, so that every mesh fits every shader.
  code = code.replace(/layout\s*\(location\s*=\s*\d+\)(?=[^\n]*\/\/\s*@vertex\s+Color\b)/g, 'layout(location=5)');
  code = numbers(code);
  const used = Object.keys(helpers).filter(h => new RegExp(`\\b${h}\\s*\\(`).test(code));
  if (used.some(h => h.startsWith('find')) && !used.includes('bitCount')) used.unshift('bitCount');
  const prelude = `#version 300 es
precision highp float;
precision highp int;
precision highp sampler2D;
${used.sort((a, b) => Object.keys(helpers).indexOf(a) - Object.keys(helpers).indexOf(b)).map(h => helpers[h] + '\n').join('')}`;
  return { stage: vertex ? 'vertex' : 'fragment', code: `${prelude}#line 1 0\n${code}`, sources, interfaces };
}

// GLSL ES has no implicit int to float conversion. These are the forms the mod uses.
function numbers(code) {
  code = code.replace(/float\[\d*\]\(\s*[\d,\s]+\)/g, m => m.replace(/\b\d+\b(?!\])/g, '$&.0'));
  for (const [from, to] of [
    ['pixel.y*textureSize(_MainTex,0).y', 'pixel.y*float(textureSize(_MainTex,0).y)'],
    ['cut <= stroke.', 'float(cut) <= stroke.'], ['cut > stroke.', 'float(cut) > stroke.'],
    ['x >= count ||', 'x >= float(count) ||'],
  ]) code = code.replaceAll(from, to);
  return code;
}

export function reflect(code) {
  const text = code.replace(/\/\*[\s\S]*?\*\//g, '');
  const blocks = [...text.matchAll(/layout\s*\(([^)]*)\)\s*(?:readonly\s+)?(uniform|buffer)\s+(\w+)\s*{([\s\S]*?)}/g)].map(m => ({
    name: m[3], kind: m[1].includes('push_constant') ? 'push' : m[2] === 'buffer' ? 'instances' : 'uniform',
    fields: [...m[4].matchAll(/^\s*(\w+)\s+(\w+)(\[[^\]]*\])?\s*;(?:[^\n]*@default\s*=\s*([^\n]+))?/gm)]
      .map(f => ({ type: f[1] + (f[3] ?? ''), name: f[2], ...(f[4] && { default: f[4].trim() }) })),
  }));
  const samplers = [...text.matchAll(/uniform\s+(sampler\w+)\s+(\w+)/g)].map(m => ({ type: m[1], name: m[2] }));
  const attributes = [...text.matchAll(/layout\s*\(location\s*=\s*(\d+)\)\s*in\s+(\w+)\s+(\w+)\s*;\s*\/\/\s*@vertex\s+(\w+)/g)]
    .map(m => ({ location: +m[1], type: m[2], name: m[3], semantic: m[4] }));
  return { blocks, samplers, attributes };
}

/** Finds the mod's shader programs in ShaderDef files. */
export function programs(xml, file) {
  return [...xml.matchAll(/<ShaderDef>([\s\S]*?)<\/ShaderDef>/g)].flatMap(([, def]) => {
    const defName = /<defName>([^<]+)/.exec(def)[1].trim();
    return [...def.matchAll(/<shaderProgram>([\s\S]*?)<\/shaderProgram>/g)].map(([, program]) => {
      const settings = Object.fromEntries([...program.matchAll(/<(\w+)>([^<]*)<\/\1>/g)].map(m => [m[1], m[2].trim()]));
      const { vertexShaderFileName: vertex = null, fragmentShaderFileName: fragment = null, ...state } = settings;
      return { defName, vertex, fragment, state, file };
    });
  });
}

// Engine vertex stages are not part of the mod. These are independent replacements with the same outputs.
const quad = `#version 300 es
precision highp float;
layout(std140) uniform VertexUniforms { mat4 ViewProj; } camera;
uniform mat4 modelMatrix;
uniform vec4 vertexColor;
layout(location=0) in vec3 inPosition;
layout(location=3) in vec4 inUv0;
out vec4 vColor;
out vec2 vUv;
void main() {
    vColor = vertexColor;
    vUv = inUv0.xy;
    gl_Position = camera.ViewProj * modelMatrix * vec4(inPosition, 1.);
}
`;
export const engine = {
  'web/quad.vert.glsl': quad,
  'web/world.vert.glsl': quad.replace('out vec4 vColor;', 'out vec4 contacts;').replace('out vec2 vUv;', 'out vec2 ground;')
    .replace('vColor = vertexColor', 'contacts = vertexColor').replace('vUv = inUv0.xy', 'ground = inPosition.xz'),
};

export const base = file => path.basename(file);

/**
 * WebGL 2 has no compute stage. A kernel of the mod that updates one small image runs here as a fragment stage instead:
 * every texel repeats the work of its row and keeps its own result. Invocations of a group take turns between barriers.
 */
export function convertKernel(name, read) {
  const { text } = expand(name, read);
  let code = text.replace(/#version 450[^\n]*\n?/, '').replace(/\/\/(?!\s*@)[^\n]*/g, '');
  const image = /layout\s*\([^)]*\)\s*uniform\s+image2D\s+(\w+)\s*;/.exec(code)?.[1];
  if (!image || /uniform\s+(?:writeonly\s+)?image2D[\s\S]*uniform\s+(?:writeonly\s+)?image2D/.test(code)) throw Error(`${name}: expected one image to read and write.`);
  const lanes = +(/local_size_x\s*=\s*(\d+)/.exec(code)?.[1] ?? 1);
  code = code.replace(/layout\s*\([^)]*local_size_x[^)]*\)\s*in\s*;/, '').replace(/layout\s*\([^)]*\)\s*uniform\s+image2D\s+\w+\s*;/, '')
    .replace(/layout\s*\(push_constant\)/, 'layout(std140)').replace(/\bshared\s+/g, '')
    .replace(new RegExp(`imageLoad\\(\\s*${image}\\s*,`, 'g'), 'cell(').replace(new RegExp(`imageStore\\(\\s*${image}\\s*,`, 'g'), 'keep(');
  const start = /void\s+main\s*\(\s*\)\s*{/.exec(code), body = code.slice(start.index + start[0].length, code.lastIndexOf('}'));
  const hoisted = [], run = turns(split(body, name), hoisted, name);
  let main = run;
  for (const { type, id } of hoisted) main = main.replace(new RegExp(`(?<![.\\w])${id}\\b(?!_)`, 'g'), `${id}_[lane]`);
  main = main.replace(/@uniform([\s\S]*?)@/g, (_, header) => header.replaceAll('[lane]', '[0]'));
  code = numbers(code.slice(0, start.index) + `void work() {\n${hoisted.map(h => `${h.type} ${h.id}_[${lanes}];\n`).join('')}${main}}\n`)
    .replaceAll('gl_LocalInvocationID.x', 'uint(lane)').replaceAll('gl_WorkGroupID.x', 'uint(gl_FragCoord.y)');
  const used = Object.keys(helpers).filter(h => new RegExp(`\\b${h}\\s*\\(`).test(code));
  if (used.some(h => h.startsWith('find')) && !used.includes('bitCount')) used.unshift('bitCount');
  return `#version 300 es
precision highp float;
precision highp int;
precision highp sampler2D;
uniform sampler2D ${image};
out vec4 result;
const int LANES = ${lanes};
vec4 cells[COLUMNS];
vec4 cell(ivec2 at) { return cells[at.x]; }
void keep(ivec2 at, vec4 value) { cells[at.x] = value; }
${used.map(h => helpers[h] + '\n').join('')}${code}void main() {
  for (int x = 0; x < COLUMNS; x++) cells[x] = texelFetch(${image}, ivec2(x, int(gl_FragCoord.y)), 0);
  work();
  result = cells[int(gl_FragCoord.x)];
}`;
}
// Cuts a block into statements. A bracketed part belongs to the statement that opens it.
function split(body, name) {
  const list = [];
  let depth = 0, from = 0;
  for (let i = 0; i < body.length; i++) {
    const c = body[i];
    if ('({['.includes(c)) depth++;
    else if (')}]'.includes(c)) depth--;
    if (depth || !(c === ';' || c === '}')) continue;
    if (c === '}' && /^\s*(?:else\b|;)/.test(body.slice(i + 1))) continue;
    list.push(body.slice(from, i + 1).trim());
    from = i + 1;
  }
  if (body.slice(from).trim()) throw Error(`${name}: unexpected end of a block.`);
  return list;
}
function turns(statements, hoisted, name) {
  let out = '', group = '';
  const flush = () => { if (group) out += `for (int lane = 0; lane < LANES; lane++) {\n${group}}\n`; group = ''; };
  for (const s of statements) {
    if (/^barrier\s*\(\s*\)\s*;$/.test(s)) { flush(); continue; }
    if (/\bbarrier\s*\(/.test(s)) {
      const loop = /^(for\s*\([^{]*\))\s*{([\s\S]*)}$/.exec(s);
      if (!loop) throw Error(`${name}: a barrier inside a branch is not supported.`);
      flush();
      out += `@uniform${loop[1]}@ {\n${turns(split(loop[2], name), hoisted, name)}}\n`;
      continue;
    }
    const made = /^(int|uint|float|bool|[iub]?vec[234])\s+(\w+)\s*(=[\s\S]*)?;$/.exec(s);
    if (made) { hoisted.push({ type: made[1], id: made[2] }); if (made[3]) group += `${made[2]} ${made[3]};\n`; continue; }
    if (/^(?:int|uint|float|bool|[iub]?vec[234])\s+\w+/.test(s)) throw Error(`${name}: declare one variable at a time: ${s}`);
    group += s + '\n';
  }
  flush();
  return out;
}
