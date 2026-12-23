// Replays the drawing calls of the game code in WebGL 2. Knows nothing about particular machines.
const CHUNK = 160 * 24; // numbers in one instanced draw, 160 records of 6 vectors

/** Shaders of the game engine are not part of the mod. These two draw plain sprites and shadows. */
const own = {
  sprite: [`#version 300 es
layout(std140) uniform VertexUniforms { mat4 ViewProj; } camera;
uniform mat4 modelMatrix;
layout(location=0) in vec3 inPosition;
layout(location=3) in vec4 inUv0;
out vec2 uv;
void main() { uv = vec2(inUv0.x, 1. - inUv0.y); gl_Position = camera.ViewProj * modelMatrix * vec4(inPosition, 1.); }`,
  `#version 300 es
precision highp float;
uniform sampler2D _MainTex; uniform vec4 _Color; uniform float cut;
in vec2 uv; out vec4 color;
void main() { color = texture(_MainTex, uv) * _Color; if (color.a < cut) discard; }`],
  // The engine's own vertex stage for programs of the mod that bring only a fragment stage. As in the game, the vertical
  // coordinate grows upwards, and _MainTex_ST turns it over for shaders that count from the top of a picture.
  quad: [`#version 300 es
layout(std140) uniform VertexUniforms { mat4 ViewProj; } camera;
uniform mat4 modelMatrix;
layout(location=0) in vec3 inPosition;
layout(location=3) in vec4 inUv0;
out vec4 vColor; out vec2 vUv;
void main() { vColor = vec4(1.); vUv = inUv0.xy; gl_Position = camera.ViewProj * modelMatrix * vec4(inPosition, 1.); }`],
  // One square over a whole image, for the kernels.
  kernel: [`#version 300 es
layout(location=0) in vec3 inPosition;
void main() { gl_Position = vec4(inPosition.xz * 2., 0., 1.); }`],
  // Colors only the parts that the red channel of the mask marks.
  complex: [null, `#version 300 es
precision highp float;
uniform sampler2D _MainTex, _MaskTex; uniform vec4 _Color; uniform float cut;
in vec2 uv; out vec4 color;
void main() { color = texture(_MainTex, uv); color.rgb *= mix(vec3(1.), _Color.rgb, texture(_MaskTex, uv).r); if (color.a < cut) discard; }`],
  ground: [`#version 300 es
layout(std140) uniform VertexUniforms { mat4 ViewProj; } camera;
uniform vec4 area;
layout(location=0) in vec3 inPosition;
out vec2 at;
void main() { at = area.xy + (inPosition.xz + .5) * area.zw; gl_Position = camera.ViewProj * vec4(at.x, 0., at.y, 1.); gl_Position.z = gl_Position.w; }`,
  `#version 300 es
precision highp float;
in vec2 at; out vec4 color;
float hash(vec2 p) { vec3 h = fract(p.xyx * vec3(.1031, .11369, .13787)); h += dot(h, h.yzx + 19.19); return fract((h.x + h.y) * h.z); }
float noise(vec2 p) { vec2 i = floor(p), f = fract(p); f = f*f*(3.-2.*f);
  return mix(mix(hash(i), hash(i+vec2(1,0)), f.x), mix(hash(i+vec2(0,1)), hash(i+1.), f.x), f.y); }
void main() {
  float big = noise(at*.37)*.6 + noise(at*.9+7.)*.4, mid = noise(at*3.1), fine = noise(at*17.)*.6 + noise(at*41.)*.4;
  float grass = smoothstep(.42,.62, big + (mid-.5)*.3);
  vec3 soil = mix(vec3(.40,.325,.245), vec3(.475,.395,.30), mid);
  vec3 green = mix(vec3(.36,.385,.215), vec3(.455,.47,.27), noise(at*5.3+3.));
  vec3 c = mix(soil, green, grass) + (fine-.5)*.085;
  float pebble = smoothstep(.93,.97, noise(at*6.+20.)) * (1.-grass);
  color = vec4(mix(c, vec3(.56,.53,.47), pebble*.7), 1.);
}`],
  shadow: [`#version 300 es
layout(std140) uniform VertexUniforms { mat4 ViewProj; } camera;
uniform vec4 area; uniform float height;
layout(location=0) in vec3 inPosition;
out vec2 at;
void main() { at = inPosition.xz*2.; vec2 p = area.xy + inPosition.xz*area.zw; gl_Position = camera.ViewProj * vec4(p.x, height, p.y, 1.); }`,
  `#version 300 es
precision highp float;
uniform vec4 _Color; uniform float soft;
in vec2 at; out vec4 color;
void main() { color = _Color; if (soft > 0.) color.a *= 1. - smoothstep(.45, 1., length(at)); }`],
  // The map of light darkens everything below it.
  light: [`#version 300 es
layout(std140) uniform VertexUniforms { mat4 ViewProj; } camera;
uniform mat4 modelMatrix;
layout(location=0) in vec3 inPosition;
layout(location=5) in vec4 inColor;
out vec3 light;
void main() { light = inColor.rgb; gl_Position = camera.ViewProj * modelMatrix * vec4(inPosition, 1.); }`,
  `#version 300 es
precision highp float;
in vec3 light; out vec4 color;
void main() { color = vec4(light, 1.); }`],
  floor: [`#version 300 es
layout(std140) uniform VertexUniforms { mat4 ViewProj; } camera;
layout(location=0) in vec3 inPosition;
layout(location=5) in vec4 inColor;
out vec4 contacts; out vec2 ground;
void main() { contacts = inColor; ground = inPosition.xz; gl_Position = camera.ViewProj * vec4(inPosition, 1.); gl_Position.z = .9998 * gl_Position.w; }`],
};

const NEAR = 8; // height of the camera above the map, enough for every altitude layer

export class Renderer {
  constructor(canvas, shaders, asset, transparent = false) {
    this.transparent = transparent;
    this.canvas = canvas;
    this.shaders = shaders;
    this.asset = asset;
    const gl = this.gl = canvas.getContext('webgl2', { antialias: true, stencil: true, alpha: transparent, powerPreference: 'low-power' });
    if (!gl) throw Error('WebGL 2 is not available.');
    this.view = gl.createBuffer();
    this.programs = new Map();
    this.textures = new Map();
    this.meshes = [];
    this.materials = [];
    this.names = [];
    this.globals = {};
    this.white = this.pixel(255, 255, 255, 255);
    this.clear = this.pixel(0, 0, 0, 0);
    this.quad = this.build([-.5, 0, -.5, -.5, 0, .5, .5, 0, .5, .5, 0, -.5], [0, 0, 0, 0, 1, 0, 1, 1, 0, 1, 0, 0], [0, 1, 2, 0, 2, 3], []);
    this.pending = [];
    this.images = new Map();
    this.floats = gl.getExtension('EXT_color_buffer_float');
    this.parallel = gl.getExtension('KHR_parallel_shader_compile');
  }
  /** Waits until everything that the last frame asked for has arrived. */
  async settled() {
    while (this.pending.length) await Promise.all(this.pending.splice(0));
  }
  pixel(...rgba) {
    const { gl } = this, t = gl.createTexture();
    gl.bindTexture(gl.TEXTURE_2D, t);
    gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA, 1, 1, 0, gl.RGBA, gl.UNSIGNED_BYTE, new Uint8Array(rgba));
    return t;
  }
  texture(path) {
    if (!path) return this.white;
    if (path[0] === '#') return this.image(path).texture;
    let entry = this.textures.get(path);
    if (entry) return entry.texture;
    const { gl } = this;
    this.textures.set(path, entry = { texture: this.clear });
    this.pending.push((async () => {
      let image;
      try { image = await createImageBitmap(await this.asset(path), { premultiplyAlpha: 'none', colorSpaceConversion: 'none' }); } catch { console.warn('No picture for', path); return; }
      const texture = gl.createTexture();
      gl.bindTexture(gl.TEXTURE_2D, texture);
      gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA, gl.RGBA, gl.UNSIGNED_BYTE, image);
      image.close();
      gl.generateMipmap(gl.TEXTURE_2D);
      gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, gl.LINEAR_MIPMAP_LINEAR);
      for (const wrap of [gl.TEXTURE_WRAP_S, gl.TEXTURE_WRAP_T]) gl.texParameteri(gl.TEXTURE_2D, wrap, gl.CLAMP_TO_EDGE);
      entry.texture = texture;
    })());
    return entry.texture;
  }
  /** An image that a kernel of the mod keeps between frames. Its name holds the size: #number:width:height. */
  image(name) {
    let image = this.images.get(name);
    if (image) return image;
    const { gl } = this, [, width, height] = name.split(':').map(Number);
    const make = () => {
      const texture = gl.createTexture(), target = gl.createFramebuffer();
      gl.bindTexture(gl.TEXTURE_2D, texture);
      gl.texStorage2D(gl.TEXTURE_2D, 1, gl.RGBA32F, width, height);
      for (const filter of [gl.TEXTURE_MIN_FILTER, gl.TEXTURE_MAG_FILTER]) gl.texParameteri(gl.TEXTURE_2D, filter, gl.NEAREST);
      gl.bindFramebuffer(gl.FRAMEBUFFER, target);
      gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.COLOR_ATTACHMENT0, gl.TEXTURE_2D, texture, 0);
      return { texture, target };
    };
    const now = make(), next = make();
    gl.bindFramebuffer(gl.FRAMEBUFFER, null);
    this.images.set(name, image = { width, height, texture: now.texture, now, next });
    return image;
  }
  /** Runs a kernel over its image: reads the last state and writes the next one. */
  compute(kernel, name, input) {
    const { gl } = this, image = this.image(name);
    const p = this.link(`${kernel}:${image.width}`, own.kernel[0], this.shaders.kernels[kernel].replaceAll('COLUMNS', image.width));
    // The first frames wait for the compiler. A kernel must not miss an input, so it is finished here.
    if (!p.ready) p.finish();
    gl.useProgram(p.program);
    this.current = null;
    gl.bindFramebuffer(gl.FRAMEBUFFER, image.next.target);
    gl.viewport(0, 0, image.width, image.height);
    gl.disable(gl.BLEND);
    gl.disable(gl.DEPTH_TEST);
    const [block] = p.blocks;
    gl.bindBuffer(gl.UNIFORM_BUFFER, block.buffer);
    new Uint8Array(block.data.buffer).set(new Uint8Array(input.buffer, input.byteOffset, input.byteLength));
    gl.bufferData(gl.UNIFORM_BUFFER, block.data, gl.DYNAMIC_DRAW);
    gl.bindBufferBase(gl.UNIFORM_BUFFER, 0, block.buffer);
    gl.activeTexture(gl.TEXTURE0);
    gl.bindTexture(gl.TEXTURE_2D, image.now.texture);
    gl.uniform1i(p.samplers[0][1], 0);
    gl.bindVertexArray(this.quad.vao);
    gl.drawElements(gl.TRIANGLES, 6, gl.UNSIGNED_SHORT, 0);
    gl.bindVertexArray(null);
    gl.bindFramebuffer(gl.FRAMEBUFFER, null);
    [image.now, image.next] = [image.next, image.now];
    image.texture = image.now.texture;
  }
  /** Forgets the images of the last scene. */
  reset() {
    const { gl } = this;
    for (const { now, next } of this.images.values()) for (const part of [now, next]) { gl.deleteTexture(part.texture); gl.deleteFramebuffer(part.target); }
    this.images.clear();
  }
  build(vertices, uv, triangles, colors) {
    const { gl } = this, vao = gl.createVertexArray(), buffers = [], buffer = () => buffers[buffers.push(gl.createBuffer()) - 1];
    gl.bindVertexArray(vao);
    const attribute = (index, data, size, bytes) => {
      if (!data.length) return;
      gl.bindBuffer(gl.ARRAY_BUFFER, buffer());
      gl.bufferData(gl.ARRAY_BUFFER, bytes ? new Uint8Array(data) : new Float32Array(data), gl.STATIC_DRAW);
      gl.enableVertexAttribArray(index);
      gl.vertexAttribPointer(index, size, bytes ? gl.UNSIGNED_BYTE : gl.FLOAT, bytes, 0, 0);
    };
    // The locations follow the engine: position 0, first UV set 3.
    attribute(0, vertices, 3, false);
    attribute(3, uv, 3, false);
    attribute(5, colors, 4, true);
    gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER, buffer());
    const large = vertices.length / 3 > 65535;
    gl.bufferData(gl.ELEMENT_ARRAY_BUFFER, new (large ? Uint32Array : Uint16Array)(triangles), gl.STATIC_DRAW);
    gl.bindVertexArray(null);
    return { vao, buffers, count: triangles.length, type: large ? gl.UNSIGNED_INT : gl.UNSIGNED_SHORT };
  }
  /** Describes a shader of the mod by its definition, or one of the engine's two sprite shaders. */
  look(name) {
    if (name === 'Light') return { queue: 5000, write: false, multiply: true, program: this.link('light', ...own.light), defaults: {} };
    // The soft shadow at the foot of a work. The mod builds its mesh and gives the darkness in the colors of the points.
    if (name === 'EdgeShadow') return { queue: 3180, write: false, multiply: true, program: this.link('light', ...own.light), defaults: {} };
    if (name === 'CutoutComplex') return { ...this.look('Cutout'), program: this.link('complex', own.sprite[0], own.complex[1]) };
    const found = this.shaders.programs.find(p => p.defName === name);
    if (!found) return { queue: name === 'Cutout' ? 2450 : 3000, cut: name === 'Cutout' ? .5 : .004, write: name === 'Cutout', program: this.link('sprite', ...own.sprite), defaults: {} };
    const world = found.engineVertex === 'MapWorldUV.vert.glsl';
    if (!this.programs.has(name)) this.link(name, world ? own.floor[0] : found.vertex ? this.shaders.code[found.vertex] : own.quad[0], this.shaders.code[found.fragment]);
    const defaults = {};
    for (const stage of [found.vertex, found.fragment]) for (const block of this.shaders.stages[stage]?.interfaces.blocks ?? [])
      for (const field of block.fields) if (field.default) defaults[field.name] = field.default.replace(/^\w+\(/, '').match(/-?[\d.]+/g).map(Number);
    if (!found.vertex) defaults._MainTex_ST = [0, 1, 1, -1];
    return { queue: +(found.state.renderQueue ?? 2000), write: found.state.depthWrite !== 'false', add: found.state.blendDstFactor === 'One', multiply: found.state.blendMode === 'MultiplyDestination',
      stencil: found.state.stencilEnabled === 'true' ? [+found.state.stencilRef, +found.state.stencilReadMask, +found.state.stencilWriteMask] : null, program: this.programs.get(name), defaults };
  }
  link(name, vertex, fragment) {
    if (this.programs.has(name)) return this.programs.get(name);
    const { gl } = this, program = gl.createProgram(), result = { program, ready: false }, shaders = [];
    this.programs.set(name, result);
    for (const [type, source] of [[gl.VERTEX_SHADER, vertex], [gl.FRAGMENT_SHADER, fragment]]) {
      const shader = gl.createShader(type);
      gl.shaderSource(shader, source);
      gl.compileShader(shader);
      shaders.push(shader);
      gl.attachShader(program, shader);
    }
    gl.linkProgram(program);
    result.finish = () => this.examine(name, result, shaders);
    // Asking for the outcome would wait for the compiler. Until it is done the parts that need the program stay hidden.
    this.pending.push((async () => {
      while (this.parallel && !gl.getProgramParameter(program, this.parallel.COMPLETION_STATUS_KHR)) await new Promise(r => setTimeout(r, 8));
      if (!result.ready) this.examine(name, result, shaders);
    })());
    return result;
  }
  examine(name, result, shaders) {
    const { gl } = this, { program } = result;
    for (const shader of shaders) if (!gl.getShaderParameter(shader, gl.COMPILE_STATUS)) throw Error(`${name}: ${gl.getShaderInfoLog(shader)}`);
    if (!gl.getProgramParameter(program, gl.LINK_STATUS)) throw Error(`${name}: ${gl.getProgramInfoLog(program)}`);
    const blocks = [], fields = new Map(), loose = new Map(), samplers = [];
    for (let b = 0; b < gl.getProgramParameter(program, gl.ACTIVE_UNIFORM_BLOCKS); b++) {
      const block = gl.getActiveUniformBlockName(program, b), bytes = gl.getActiveUniformBlockParameter(program, b, gl.UNIFORM_BLOCK_DATA_SIZE);
      gl.uniformBlockBinding(program, b, b);
      const kind = block === 'VertexUniforms' ? 'view' : block === '_Transit' || block === '_DrillData' ? 'instances' : 'values';
      blocks.push({ kind, buffer: kind === 'view' ? this.view : gl.createBuffer(), data: new Float32Array(bytes / 4) });
      if (kind !== 'values') continue;
      const indices = [...gl.getActiveUniformBlockParameter(program, b, gl.UNIFORM_BLOCK_ACTIVE_UNIFORM_INDICES)];
      const offsets = gl.getActiveUniforms(program, indices, gl.UNIFORM_OFFSET);
      indices.forEach((index, i) => fields.set(gl.getActiveUniform(program, index).name.replace(/^.*\./, ''),
        { block: blocks[b], offset: offsets[i] / 4, size: { [gl.FLOAT]: 1, [gl.FLOAT_VEC2]: 2, [gl.FLOAT_VEC3]: 3, [gl.FLOAT_VEC4]: 4, [gl.FLOAT_MAT4]: 16 }[gl.getActiveUniform(program, index).type] ?? 1 }));
    }
    for (let u = 0; u < gl.getProgramParameter(program, gl.ACTIVE_UNIFORMS); u++) {
      const info = gl.getActiveUniform(program, u), location = gl.getUniformLocation(program, info.name);
      if (!location) continue;
      if (info.type === gl.SAMPLER_2D) samplers.push([info.name, location]); else loose.set(info.name, { location, type: info.type });
    }
    Object.assign(result, { blocks, fields, loose, samplers, ready: true });
  }
  use(p, values, textures = {}) {
    const { gl } = this;
    if (this.current !== p) { gl.useProgram(p.program); this.current = p; }
    for (const [name, value] of Object.entries(values)) {
      const field = p.fields.get(name);
      if (field) { for (let i = 0; i < field.size; i++) field.block.data[field.offset + i] = value[i] ?? 0; continue; }
      const free = p.loose.get(name);
      if (!free) continue;
      if (free.type === gl.FLOAT_MAT4) gl.uniformMatrix4fv(free.location, false, value);
      else if (free.type === gl.FLOAT_VEC4) gl.uniform4fv(free.location, value);
      else gl.uniform1f(free.location, value[0]);
    }
    p.blocks.forEach((b, i) => {
      if (b.kind === 'values') { gl.bindBuffer(gl.UNIFORM_BUFFER, b.buffer); gl.bufferData(gl.UNIFORM_BUFFER, b.data, gl.DYNAMIC_DRAW); }
      gl.bindBufferBase(gl.UNIFORM_BUFFER, i, b.buffer);
    });
    p.samplers.forEach(([name, location], unit) => {
      gl.activeTexture(gl.TEXTURE0 + unit);
      gl.bindTexture(gl.TEXTURE_2D, textures[name] === undefined ? this.white : this.texture(textures[name]));
      gl.uniform1i(location, unit);
    });
  }

  // Called by the game code before a mesh or material appears for the first time.
  mesh(id, vertices, uv, triangles, colors) {
    const old = this.meshes[id];
    if (old) { this.gl.deleteVertexArray(old.vao); old.buffers.forEach(b => this.gl.deleteBuffer(b)); }
    this.meshes[id] = this.build(vertices, uv, triangles, colors);
  }
  material(id, shader, textures, values, color) {
    const map = Object.fromEntries(textures.split('|').filter(Boolean).map(t => t.split('=')));
    Object.values(map).forEach(t => this.texture(t));
    const look = this.look(shader), own = Object.fromEntries(values.split('|').filter(Boolean).map(v => v.split('=')).map(([k, v]) => [k, v.split(',').map(Number)]));
    this.materials[id] = { ...look, defaults: { ...look.defaults, ...own }, textures: map, color };
  }
  property(id, name) { this.names[id] = name; }

  submit(bytes) {
    const f = new Float32Array(bytes.buffer, bytes.byteOffset, bytes.byteLength / 4), list = [], marks = [];
    for (let i = 0; i < f.length;) {
      const kind = f[i];
      if (kind === 0) {
        const [, mesh, material, count, x, y, z, turn, sx, sy, sz, properties, floats, tilt] = f.subarray(i, i + 14);
        i += 14;
        const values = {};
        for (let p = 0; p < properties; p++, i += 5) values[this.names[f[i]]] = f.subarray(i + 1, i + 5);
        list.push({ mesh, m: this.materials[material], count, x, y, z, turn, tilt, sx, sy, sz, values, data: floats ? f.subarray(i, i + floats) : null, order: list.length });
        i += floats;
      } else if (kind === 1) { marks.push({ kind, area: f.subarray(i + 1, i + 5) }); i += 5; }
      else if (kind === 2) { marks.push({ kind, area: f.subarray(i + 1, i + 5), color: f.subarray(i + 5, i + 9) }); i += 9; }
      else if (kind === 4) {
        const [, kernel, image, floats] = f.subarray(i, i + 4);
        i += 4;
        this.compute(this.names[kernel], this.names[image], f.subarray(i, i + floats));
        i += floats;
      }
      else { this.globals[this.names[f[i + 1]]] = [...f.subarray(i + 2, i + 6)]; i += 6; }
    }
    this.draw(list, marks);
  }
  camera(x, z, width, height) { Object.assign(this, { x, z, width, height }); }

  draw(list, marks) {
    const { gl } = this, sx = 2 / this.width, sz = 2 / this.height;
    gl.viewport(0, 0, this.canvas.width, this.canvas.height);
    gl.depthMask(true);
    gl.clearColor(...this.transparent ? [0, 0, 0, 0] : [.3, .28, .24, 1]);
    gl.stencilMask(255);
    gl.clear(gl.COLOR_BUFFER_BIT | gl.DEPTH_BUFFER_BIT | gl.STENCIL_BUFFER_BIT);
    gl.enable(gl.BLEND);
    gl.blendFuncSeparate(gl.SRC_ALPHA, gl.ONE_MINUS_SRC_ALPHA, gl.ONE, gl.ONE_MINUS_SRC_ALPHA);
    gl.enable(gl.DEPTH_TEST);
    gl.depthFunc(gl.LEQUAL);
    gl.bindBuffer(gl.UNIFORM_BUFFER, this.view);
    // Looks straight down. Height only decides what covers what.
    gl.bufferData(gl.UNIFORM_BUFFER, new Float32Array([sx, 0, 0, 0, 0, 0, -2 / NEAR, 0, 0, sz, 0, 0, -this.x * sx, -this.z * sz, 1, 1]), gl.DYNAMIC_DRAW);
    this.current = null;
    const plain = (program, values) => { if (!program.ready) return; this.use(program, values); gl.bindVertexArray(this.quad.vao); gl.drawElements(gl.TRIANGLES, 6, gl.UNSIGNED_SHORT, 0); };
    if (!this.transparent) plain(this.link('ground', ...own.ground), { area: [this.x - this.width / 2, this.z - this.height / 2, this.width, this.height] });
    const shadows = this.link('shadow', ...own.shadow);
    let drawn = false;
    // Opaque and cut-out parts first, then blended ones from the bottom up within each queue of the game.
    list.sort((a, b) => a.m.queue - b.m.queue || a.y - b.y || a.order - b.order);
    for (const d of list) {
      if (!d.m.program.ready) continue;
      if (!drawn && d.m.queue > 2000) {
        drawn = true;
        gl.depthMask(false);
        for (const s of marks) if (s.kind === 1) plain(shadows, { area: s.area, height: [.02], _Color: [.07, .06, .05, .42], soft: [1] });
      }
      const a = d.turn * Math.PI / 180, c = Math.cos(a), s = Math.sin(a), t = d.tilt * Math.PI / 180, ct = Math.cos(t), st = Math.sin(t), mesh = this.meshes[d.mesh];
      const matrix = [c * d.sx, 0, -s * d.sx, 0, s * st * d.sy, ct * d.sy, c * st * d.sy, 0, s * ct * d.sz, -st * d.sz, c * ct * d.sz, 0, d.x, d.y, d.z, 1];
      gl.depthMask(d.m.write);
      gl.blendFuncSeparate(gl.SRC_ALPHA, d.m.add ? gl.ONE : gl.ONE_MINUS_SRC_ALPHA, d.m.add ? gl.ZERO : gl.ONE, d.m.add ? gl.ONE : gl.ONE_MINUS_SRC_ALPHA);
      // Shadows of the mod mark the ground, so that two of them do not make it darker twice.
      if (d.m.stencil) {
        const [ref, read, write] = d.m.stencil;
        gl.enable(gl.STENCIL_TEST);
        gl.stencilFunc(gl.GREATER, ref, read);
        gl.stencilOp(gl.KEEP, gl.KEEP, gl.REPLACE);
        gl.stencilMask(write);
      } else gl.disable(gl.STENCIL_TEST);
      if (d.m.multiply) gl.blendFunc(gl.DST_COLOR, gl.ZERO);
      this.use(d.m.program, { ...d.m.defaults, _Color: d.m.color, cut: [d.m.cut ?? 0], ...this.globals, ...d.values, modelMatrix: matrix }, d.m.textures);
      gl.bindVertexArray(mesh.vao);
      if (!d.data) { gl.drawElements(gl.TRIANGLES, mesh.count, mesh.type, 0); continue; }
      const block = d.m.program.blocks.find(b => b.kind === 'instances'), words = d.data.length / d.count;
      if (words % 4) { // several instances share one record
        block.data.set(d.data);
        gl.bindBuffer(gl.UNIFORM_BUFFER, block.buffer);
        gl.bufferData(gl.UNIFORM_BUFFER, block.data, gl.DYNAMIC_DRAW);
        gl.drawElementsInstanced(gl.TRIANGLES, mesh.count, mesh.type, 0, d.count);
        continue;
      }
      for (let at = 0; at < d.data.length; at += CHUNK) {
        const part = d.data.subarray(at, at + CHUNK);
        block.data.set(part);
        gl.bindBuffer(gl.UNIFORM_BUFFER, block.buffer);
        gl.bufferData(gl.UNIFORM_BUFFER, block.data, gl.DYNAMIC_DRAW);
        gl.drawElementsInstanced(gl.TRIANGLES, mesh.count, mesh.type, 0, part.length / words);
      }
    }
    gl.disable(gl.DEPTH_TEST);
    gl.disable(gl.STENCIL_TEST);
    for (const m of marks) if (m.kind === 2) {
      const line = 3 * this.width / this.canvas.width, [x, z, w, h] = m.area;
      plain(shadows, { area: [x, z, Math.max(w, line), Math.max(h, line)], height: [1], _Color: m.color, soft: [0] });
    }
    gl.bindVertexArray(null);
  }
}
