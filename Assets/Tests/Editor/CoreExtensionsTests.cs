using NUnit.Framework;

namespace NebulaSoft.Tests
{
    public sealed class CoreExtensionsTests
    {
        [Test]
        public void SetRandomSign_KeepsMagnitude_AndProducesBothSigns()
        {
            UnityEngine.Random.InitState(1234);
            bool sawPositive = false, sawNegative = false;
            for (int i = 0; i < 200; i++)
            {
                int i32 = 7.SetRandomSign();
                float f32 = 2.5f.SetRandomSign();
                double f64 = 3.25.SetRandomSign();
                Assert.That(System.Math.Abs(i32), Is.EqualTo(7));
                Assert.That(System.Math.Abs(f32), Is.EqualTo(2.5f));
                Assert.That(System.Math.Abs(f64), Is.EqualTo(3.25));
                sawPositive |= i32 > 0;
                sawNegative |= i32 < 0;
            }
            Assert.That(sawPositive && sawNegative, Is.True);
            Assert.That(0.SetRandomSign(), Is.Zero);
        }
    }
}
