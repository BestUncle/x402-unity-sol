# API Documentation for the x402 Payment Protocol on Solana

## Overview

The x402 Payment Protocol is designed to facilitate seamless payment processing on the Solana blockchain. This document provides an overview of the API endpoints, their usage, and the expected responses.

## API Endpoints

### 1. Create Payment

- **Endpoint:** `/api/payments/create`
- **Method:** POST
- **Description:** Initiates a new payment transaction.
- **Request Body:**
  ```json
  {
    "amount": "number",
    "currency": "string",
    "recipient": "string",
    "metadata": "object"
  }
  ```
- **Response:**
  - **Success:**
    ```json
    {
      "transactionId": "string",
      "status": "string"
    }
    ```
  - **Error:**
    ```json
    {
      "error": "string"
    }
    ```

### 2. Get Payment Status

- **Endpoint:** `/api/payments/status/{transactionId}`
- **Method:** GET
- **Description:** Retrieves the status of a payment transaction.
- **Response:**
  - **Success:**
    ```json
    {
      "transactionId": "string",
      "status": "string",
      "details": "object"
    }
    ```
  - **Error:**
    ```json
    {
      "error": "string"
    }
    ```

### 3. List Payments

- **Endpoint:** `/api/payments`
- **Method:** GET
- **Description:** Retrieves a list of all payment transactions.
- **Response:**
  - **Success:**
    ```json
    [
      {
        "transactionId": "string",
        "amount": "number",
        "currency": "string",
        "recipient": "string",
        "status": "string"
      }
    ]
    ```
  - **Error:**
    ```json
    {
      "error": "string"
    }
    ```

## Error Handling

All API responses will include an error object in case of failure. The error object will contain a descriptive message to help diagnose the issue.

## Conclusion

This API documentation provides a comprehensive guide to the x402 Payment Protocol on Solana. For further details, please refer to the manual documentation or contact support.