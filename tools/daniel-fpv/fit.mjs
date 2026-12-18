// Run with a local Sculta checkout. WASM sessions require explicit asset registration.
import {pathToFileURL} from 'node:url';
import {resolve} from 'node:path';
import fs from 'node:fs';
const {loadSculta}=await import(pathToFileURL(resolve(process.argv[2],'lib/index.mjs')));
const engine=await loadSculta();
for(const side of ['L','R']){
    const session=engine.createSession();
    session.insertAsset('arm.obj',fs.readFileSync(side+'.obj'));
    const result=session.eval('arm = load("arm.obj") | rot(0,0,-31.7989) | move(-.48,0,0) | rot(0,-36.8699,0) | scale(.44)',{strict:false});
    const mesh=result.parts.arm;
    console.log(side,mesh.verts,mesh.tris,mesh.boundary_edges,mesh.consistent_winding);
    if(!mesh.consistent_winding || mesh.nan_verts || mesh.degenerate_faces)throw Error('Invalid geometry');
    fs.writeFileSync(side+'.fit.obj',session.exportBytes('obj'));
    session.free();
}
