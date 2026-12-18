using System.Runtime.CompilerServices;

// EditMode tests mutate generated maps through the internal setters to
// prove RingMapGenerator.Validate rejects broken geometry, and drive
// RunEconomy's internal mutators directly. Production assemblies
// (Gameplay included) keep both internal: the economy is read-only
// outside Core and mutates only through the states' gated wrappers.
[assembly: InternalsVisibleTo("BulletCrypt.Tests.EditMode")]
