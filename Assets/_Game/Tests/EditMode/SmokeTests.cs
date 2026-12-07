using System.Linq;
using NUnit.Framework;

namespace DoggoToss.Tests
{
    public class SmokeTests
    {
        [Test]
        public void CoreAssembly_HasNoEngineReference()
        {
            var refs = typeof(DoggoToss.Core.AssemblyMarker).Assembly.GetReferencedAssemblies();
            Assert.That(refs.Where(r => r.Name.StartsWith("UnityEngine")), Is.Empty);
        }
    }
}
