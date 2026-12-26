// Fast 32-bit blits for the browser: the wasm build of SDL blends one pixel at a time, this does four (SIMD).
// Works directly on the memory of the Python runtime (imported), owns no data itself.
// Pixels are 0xAARRGGBB. Build: npx asc blit.ts -o blit.wasm -O3 --runtime stub --importMemory --enable simd --noAssert
//
// mode 0: alpha blend onto a surface without alpha   mode 1: alpha blend onto a surface with alpha   mode 2: add RGB
// ga: alpha of the whole source surface (255 = none)

@inline function div255(x: v128): v128 {              // exact for 0..65025
  const t = i16x8.add(x, i16x8.splat(128));
  return i16x8.shr_u(i16x8.add(t, i16x8.shr_u(t, 8)), 8);
}

@inline function blend4(s: v128, d: v128, mode: i32, ga: i32): v128 {
  if (mode == 2) return i8x16.add_sat_u(d, v128.and(s, i32x4.splat(0x00ffffff)));
  // alpha of every pixel in all four of its 16-bit channels
  let al = i16x8.extend_low_i8x16_u(i8x16.shuffle(s, s, 3, 3, 3, 3, 7, 7, 7, 7, 11, 11, 11, 11, 15, 15, 15, 15));
  let ah = i16x8.extend_high_i8x16_u(i8x16.shuffle(s, s, 3, 3, 3, 3, 7, 7, 7, 7, 11, 11, 11, 11, 15, 15, 15, 15));
  if (ga != 255) {
    const g = i16x8.splat(<i16>ga);
    al = div255(i16x8.mul(al, g));
    ah = div255(i16x8.mul(ah, g));
  }
  const full = i16x8.splat(255);
  const sc = v128.or(s, i32x4.splat(<i32>0xff000000));  // source alpha counts as 255: result alpha = a + d * (1 - a)
  const lo = div255(i16x8.add(i16x8.mul(i16x8.extend_low_i8x16_u(sc), al), i16x8.mul(i16x8.extend_low_i8x16_u(d), i16x8.sub(full, al))));
  const hi = div255(i16x8.add(i16x8.mul(i16x8.extend_high_i8x16_u(sc), ah), i16x8.mul(i16x8.extend_high_i8x16_u(d), i16x8.sub(full, ah))));
  let r = i8x16.narrow_i16x8_u(lo, hi);
  if (mode == 1) {                                     // empty target pixel: take the colour as it is
    const a = v128.and(r, i32x4.splat(<i32>0xff000000));
    const empty = i32x4.eq(v128.and(d, i32x4.splat(<i32>0xff000000)), i32x4.splat(0));
    r = v128.bitselect(v128.or(v128.and(s, i32x4.splat(0x00ffffff)), a), r, empty);
  }
  return r;
}

export function blit(dst: usize, dpitch: i32, src: usize, spitch: i32, w: i32, h: i32, mode: i32, ga: i32): void {
  const mask = i32x4.splat(mode == 2 ? 0x00ffffff : <i32>0xff000000);
  const w4 = w & ~3;
  for (let y = 0; y < h; y++) {
    let s = src, d = dst;
    for (let x = 0; x < w4; x += 4) {
      const p = v128.load(s);
      const m = v128.and(p, mask);
      if (v128.any_true(m)) {                          // mostly empty sprites cost almost nothing
        if (mode != 2 && ga == 255 && i32x4.all_true(i32x4.eq(m, mask))) v128.store(d, p);
        else v128.store(d, blend4(p, v128.load(d), mode, ga));
      }
      s += 16; d += 16;
    }
    for (let x = w4; x < w; x++) {
      const p = v128.load32_zero(s);
      if (v128.any_true(v128.and(p, mask))) v128.store32_lane(d, blend4(p, v128.load32_zero(d), mode, ga), 0);
      s += 4; d += 4;
    }
    src += spitch; dst += dpitch;
  }
}
