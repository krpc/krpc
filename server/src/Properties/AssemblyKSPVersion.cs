using System;

[AttributeUsage (AttributeTargets.Assembly)]
sealed class AssemblyKSPVersionAttribute : Attribute
{
    public AssemblyKSPVersionAttribute (string version)
    {
        Version = version;
    }

    public string Version { get; private set; }
}
