using System;
using System.Collections.Generic;
using System.Configuration;
using System.Net;
using Microsoft.Extensions.Configuration;
using Razorpay.Api;

namespace EventEase.Services
{
    public class RazorpayHelper
    {
        private readonly string _keyId;
        private readonly string _keySecret;
        private readonly RazorpayClient _client;

        public RazorpayHelper()
        {
            // Get keys from app settings or use test keys for development
            //_keyId = ConfigurationManager.AppSettings["RazorpayKeyId"] ?? "rzp_test_your_test_key";
            //_keySecret = ConfigurationManager.AppSettings["RazorpayKeySecret"] ?? "your_test_secret";

            // Enforce TLS 1.2 for security
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;

            _client = new RazorpayClient(_keyId, _keySecret);
        }

        public class OrderResponse
        {
            public string OrderId { get; set; }
            public string RazorpayKey { get; set; }
            public int Amount { get; set; }
            public string Currency { get; set; }
            public string Receipt { get; set; }
            public string Notes { get; set; }
        }

        /// <summary>
        /// Creates a Razorpay order
        /// </summary>
        public OrderResponse CreateOrder(int amount, string currency = "INR", string receipt = "", Dictionary<string, string> notes = null)
        {
            try
            {
                var options = new Dictionary<string, object>
                {
                    { "amount", amount },
                    { "currency", currency },
                    { "payment_capture", 1 } // Auto-capture payment
                };

                if (!string.IsNullOrEmpty(receipt))
                    options.Add("receipt", receipt);

                if (notes != null)
                    options.Add("notes", notes);

                // Create order
                Order order = _client.Order.Create(options);

                return new OrderResponse
                {
                    OrderId = order["id"].ToString(),
                    RazorpayKey = _keyId,
                    Amount = amount,
                    Currency = currency,
                    Receipt = receipt,
                    Notes = notes != null ? Newtonsoft.Json.JsonConvert.SerializeObject(notes) : null
                };
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error creating Razorpay order: {ex.Message}");
                throw new Exception($"Failed to create Razorpay order: {ex.Message}");
            }
        }

        public class PaymentVerification
        {
            public bool IsVerified { get; set; }
            public string PaymentId { get; set; }
            public string OrderId { get; set; }
            public string Signature { get; set; }
        }

        /// <summary>
        /// Verifies payment signature
        /// </summary>
        public PaymentVerification VerifyPayment(string orderId, string paymentId, string signature)
        {
            try
            {
                var attributes = new Dictionary<string, string>
                {
                    { "razorpay_order_id", orderId },
                    { "razorpay_payment_id", paymentId },
                    { "razorpay_signature", signature }
                };

                // Verify signature
                Utils.verifyPaymentSignature(attributes);

                return new PaymentVerification
                {
                    IsVerified = true,
                    PaymentId = paymentId,
                    OrderId = orderId,
                    Signature = signature
                };
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Payment verification failed: {ex.Message}");
                return new PaymentVerification
                {
                    IsVerified = false,
                    PaymentId = paymentId,
                    OrderId = orderId,
                    Signature = signature
                };
            }
        }

        /// <summary>
        /// Get payment details by payment ID
        /// </summary>
        public Payment GetPaymentDetails(string paymentId)
        {
            try
            {
                return _client.Payment.Fetch(paymentId);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error fetching payment details: {ex.Message}");
                throw new Exception($"Failed to fetch payment details: {ex.Message}");
            }
        }
    }
}