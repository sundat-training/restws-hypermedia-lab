FROM php:8.3-cli

WORKDIR /app

RUN apt-get update && apt-get install -y curl && rm -rf /var/lib/apt/lists/*

COPY index.php .

EXPOSE 3000

CMD ["php", "-S", "0.0.0.0:3000", "index.php"]
