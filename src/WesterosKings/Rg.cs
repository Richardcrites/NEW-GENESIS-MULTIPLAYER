using System;

namespace WesterosKings;

[Flags]
internal enum Rg
{
	K = 1,
	N = 2,
	I = 4,
	E = 8,
	All = 0xF,
	Westeros = 7
}
