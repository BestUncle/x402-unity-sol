using NUnit.Framework;

[TestFixture]
public class X402PaymentProcessorTests
{
    private X402PaymentProcessor paymentProcessor;

    [SetUp]
    public void Setup()
    {
        paymentProcessor = new X402PaymentProcessor();
    }

    [Test]
    public void Test_ProcessPayment_ValidTransaction()
    {
        // Arrange
        var transaction = new Transaction { /* Initialize with valid data */ };

        // Act
        var result = paymentProcessor.ProcessPayment(transaction);

        // Assert
        Assert.IsTrue(result.IsSuccess);
        Assert.IsNotNull(result.TransactionId);
    }

    [Test]
    public void Test_ProcessPayment_InvalidTransaction()
    {
        // Arrange
        var transaction = new Transaction { /* Initialize with invalid data */ };

        // Act
        var result = paymentProcessor.ProcessPayment(transaction);

        // Assert
        Assert.IsFalse(result.IsSuccess);
        Assert.IsNull(result.TransactionId);
    }

    [Test]
    public void Test_Configuration_LoadsCorrectly()
    {
        // Arrange
        var config = new X402PaymentConfig();

        // Act
        paymentProcessor.Configure(config);

        // Assert
        Assert.AreEqual(config.SomeSetting, paymentProcessor.CurrentConfig.SomeSetting);
    }
}