using System;

[AttributeUsage (AttributeTargets.Assembly)]
sealed class AssemblyKSPVersionAttribute : Attribute
{
    public AssemblyKSPVersionAttribute (string maxVersion)
    {
        MaxVersion = maxVersion;
    }

    public string MaxVersion { get; private set; }
}
