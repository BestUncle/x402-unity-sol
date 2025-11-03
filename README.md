# x402-solana-upm

## Overview
The x402 payment protocol is designed for seamless integration with the Solana blockchain, enabling efficient payment processing and transaction management. This package provides the necessary tools and utilities to implement the x402 protocol in Unity projects.

## Installation
To install the x402 package, add the following entry to your `manifest.json` file located in your Unity project's `Packages` directory:

```json
{
  "dependencies": {
    "com.yourcompany.x402-solana-upm": "file:../path/to/x402-solana-upm"
  }
}
```

Make sure to replace `../path/to/x402-solana-upm` with the actual relative path to the package.

## Usage
After installation, you can start using the x402 payment protocol in your Unity project. The main components include:

- **X402PaymentProcessor**: Handles payment processing logic.
- **X402PaymentConfig**: Manages configuration settings for payment processing.
- **SolanaRpcClient**: Facilitates RPC calls to the Solana blockchain.
- **SolanaWebSocketClient**: Manages WebSocket connections to the Solana blockchain.
- **SolanaKeypair**: Represents a Solana keypair for signing transactions.
- **X402Logger**: Provides logging utilities for debugging and monitoring.

## Demo
A demo scene is included in the package to showcase the functionality of the x402 payment protocol. To run the demo:

1. Open the `X402Demo` scene located in the `Samples` folder.
2. Follow the instructions in the `Samples/X402Demo/README.md` for setup and execution.

## Hackathon Information
This project is developed as part of the Solana x402 Hackathon 2025. For more details, visit the official hackathon website.

## Contributing
Contributions are welcome! Please submit a pull request or open an issue for any enhancements or bug fixes.

## License
This project is licensed under the MIT License. See the LICENSE file for more details.