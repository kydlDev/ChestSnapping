How do I fine-tune where the snap points of one chest sit?

Write it into `[Offsets] PrefabAdjustments`, one entry per chest, separated by `;`: `MyMod_Crate: shift=0,0.05,0 grow=-0.05,0,-0.05 p9=0,0.02,0`. `shift` moves all points, `grow` adds to the half-size of the box per axis (negative shrinks it), `pN` moves point N (1-14, the Q / E order). Distances are metres along the chest's own axes (+X right, +Y up, +Z front), with `.` as the decimal separator. `[General] Enable Offsets` switches all adjustments off.
