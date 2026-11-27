Why are the snap points in the wrong place?

Some modded chests have an oversized invisible collider or an off-center model, so the measured box is too big or shifted. Fix it per chest in the F6 **Offsets** tab (see the FAQ entry on fine-tuning the snap points). `[Prefabs] VisibleBounds` (on by default) also measures the visible model, which already fixes most chests whose collider is too big. With `[Prefabs] Global Visible Bounds` off, each chest in the Offsets tab has its own **Visible Bounds** checkbox instead.
