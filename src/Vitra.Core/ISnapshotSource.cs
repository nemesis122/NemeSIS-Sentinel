using System;

namespace Vitra.Core;

public interface ISnapshotSource : IDisposable
{
	Snapshot Read();
}
