using UnityEngine;

public class DemoPaymentManager : MonoBehaviour
{
    private X402PaymentProcessor paymentProcessor;
    private X402PaymentConfig paymentConfig;

    void Start()
    {
        paymentConfig = new X402PaymentConfig();
        paymentProcessor = new X402PaymentProcessor(paymentConfig);
    }

    public void ProcessPayment(decimal amount)
    {
        if (paymentProcessor != null)
        {
            paymentProcessor.SendPayment(amount);
        }
        else
        {
            Debug.LogError("Payment processor is not initialized.");
        }
    }
}