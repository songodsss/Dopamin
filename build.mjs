// src/ 를 합쳐서 index.html 하나로 만듦: node build.mjs
import { readFileSync, writeFileSync } from 'fs';
const html = readFileSync('src/index.src.html', 'utf8')
  .replace('/*@@CHARS@@*/', () => readFileSync('src/chars.part.js', 'utf8'))
  .replace('/*@@GAME@@*/', () => readFileSync('src/game.js', 'utf8'));
writeFileSync('index.html', html);
console.log('index.html', html.length, 'bytes');
