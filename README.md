# Hypermedia Lab: HATEOAS mit Buchladen API

HATEOAS (Hypertext as the Engine of Application State) ermöglicht es Clients, die API durch Links zu entdecken, ohne die URL-Struktur zu kennen.

## Ziel

1. HATEOAS-Links zu Responses hinzufügen
2. Pagination mit Navigations-Links
3. HAL-_embedded für eingebettete Ressourcen
4. Client schreiben, der Links folgt

## Voraussetzungen

- Docker & Docker Compose
- Grundlagen aus design-first-lab

---

## Übung 1: HATEOAS zu Buchladen API hinzufügen

### Aufgabe

Erweitere die Buchladen API um HATEOAS-Links. Jede Response enthält ein `_links`-Objekt mit verfügbaren Aktionen.

### Ausgangszustand (ohne HATEOAS)

```json
GET /books/1

{
  "id": 1,
  "title": "Der Grüffelo",
  "author_id": 1,
  "price": 12.99
}
```

### Zielzustand (mit HATEOAS)

```json
GET /books/1

{
  "id": 1,
  "title": "Der Grüffelo",
  "author_id": 1,
  "price": 12.99,
  "_links": {
    "self": { "href": "/books/1" },
    "collection": { "href": "/books" },
    "update": { "href": "/books/1", "method": "PUT" },
    "delete": { "href": "/books/1", "method": "DELETE" },
    "author": { "href": "/authors/1" }
  }
}
```

**Erklärung:** Mit HATEOAS enthält die Response alle verfügbaren Aktionen als Links. Der Client kann die API durch Links entdecken.

---

## Übung 2: Links-Hilfsfunktion implementieren

### Aufgabe

Erstelle eine Funktion, die jedem Buch HATEOAS-Links hinzufügt.

### PHP Implementierung

```php
<?php

function addBookLinks(array $book, string $baseUrl): array
{
    $links = [
        'self' => ['href' => "{$baseUrl}/books/{$book['id']}"],
        'collection' => ['href' => "{$baseUrl}/books"],
        'update' => ['href' => "{$baseUrl}/books/{$book['id']}", 'method' => 'PUT'],
        'delete' => ['href' => "{$baseUrl}/books/{$book['id']}", 'method' => 'DELETE']
    ];
    
    if (!empty($book['author_id'])) {
        $links['author'] = ['href' => "{$baseUrl}/authors/{$book['author_id']}"];
    }
    
    return array_merge($book, ['_links' => $links]);
}
```

### Node.js Implementierung

```typescript
function addBookLinks(book: Book, baseUrl: string) {
    const links: Record<string, any> = {
        self: { href: `${baseUrl}/books/${book.id}` },
        collection: { href: `${baseUrl}/books` },
        update: { href: `${baseUrl}/books/${book.id}`, method: 'PUT' },
        delete: { href: `${baseUrl}/books/${book.id}`, method: 'DELETE' }
    };
    
    if (book.author_id) {
        links['author'] = { href: `${baseUrl}/authors/${book.author_id}` };
    }
    
    return { ...book, _links: links };
}
```

### C# Implementierung

```csharp
public static BookResponse AddBookLinks(Book book, string baseUrl)
{
    var links = new Dictionary<string, object>
    {
        ["self"] = new { href = $"{baseUrl}/books/{book.Id}" },
        ["collection"] = new { href = $"{baseUrl}/books" },
        ["update"] = new { href = $"{baseUrl}/books/{book.Id}", method = "PUT" },
        ["delete"] = new { href = $"{baseUrl}/books/{book.Id}", method = "DELETE" }
    };
    
    if (book.AuthorId.HasValue)
    {
        links["author"] = new { href = $"{baseUrl}/authors/{book.AuthorId.Value}" };
    }
    
    return new BookResponse
    {
        Id = book.Id,
        Title = book.Title,
        AuthorId = book.AuthorId,
        Price = book.Price,
        _links = links
    };
}
```

---

## Übung 3: Pagination mit Navigations-Links

### Aufgabe

Erweitere die paginierte Listen-Response um first/previous/next/last Links.

### Response-Beispiel

```json
GET /books?page=2&limit=10

{
  "data": [...],
  "meta": {
    "page": 2,
    "limit": 10,
    "totalItems": 50,
    "totalPages": 5
  },
  "_links": {
    "self": { "href": "/books?page=2&limit=10" },
    "first": { "href": "/books?page=1&limit=10" },
    "previous": { "href": "/books?page=1&limit=10" },
    "next": { "href": "/books?page=3&limit=10" },
    "last": { "href": "/books?page=5&limit=10" }
  }
}
```

### PHP Implementierung

```php
function addPaginationLinks(array $books, int $page, int $limit,
                           int $totalItems, string $baseUrl): array
{
    $totalPages = (int)ceil($totalItems / $limit);
    
    $links = [
        'self' => ['href' => "{$baseUrl}/books?page={$page}&limit={$limit}"],
        'first' => ['href' => "{$baseUrl}/books?page=1&limit={$limit}"],
        'last' => ['href' => "{$baseUrl}/books?page={$totalPages}&limit={$limit}"]
    ];
    
    if ($page > 1) {
        $links['previous'] = [
            'href' => "{$baseUrl}/books?page=" . ($page - 1) . "&limit={$limit}"
        ];
    }
    
    if ($page < $totalPages) {
        $links['next'] = [
            'href' => "{$baseUrl}/books?page=" . ($page + 1) . "&limit={$limit}"
        ];
    }
    
    return [
        'data' => array_map(fn($b) => addBookLinks($b, $baseUrl), $books),
        'meta' => ['page' => $page, 'limit' => $limit,
                   'totalItems' => $totalItems, 'totalPages' => $totalPages],
        '_links' => $links
    ];
}
```

---

## Übung 4: HAL-_embedded für eingebettete Ressourcen

### Aufgabe

Erweitere Buch-Responses um eingebettete Ressourcen mit `_embedded`.

### Response-Beispiel

```json
GET /books/1

{
  "id": 1,
  "title": "Der Grüffelo",
  "_links": {
    "self": { "href": "/books/1" },
    "collection": { "href": "/books" },
    "author": { "href": "/authors/1" }
  },
  "_embedded": {
    "author": {
      "id": 1,
      "name": "Julia Donaldson",
      "_links": {
        "self": { "href": "/authors/1" }
      }
    }
  }
}
```

### PHP Implementierung

```php
function addEmbeddedResources(array $book, string $baseUrl): array
{
    $embedded = [];
    
    if (!empty($book['author_id'])) {
        $author = getAuthor($book['author_id']);
        $embedded['author'] = array_merge(
            $author,
            ['_links' => ['self' => ['href' => "{$baseUrl}/authors/{$author['id']}"]]]
        );
    }
    
    $result = addBookLinks($book, $baseUrl);
    if (!empty($embedded)) {
        $result['_embedded'] = $embedded;
    }
    
    return $result;
}
```

---

## Übung 5: Client, der Links folgt

### Aufgabe

Schreibe einen Client, der HATEOAS-Links nutzt, um Aktionen auszuführen.

### Node.js Client

```typescript
class HypermediaClient {
    constructor(private baseUrl: string) {}
    
    async getBooks(page: number = 1): Promise<any> {
        const response = await fetch(`${this.baseUrl}/books?page=${page}`);
        return response.json();
    }
    
    async getBook(id: number): Promise<any> {
        const response = await fetch(`${this.baseUrl}/books/${id}`);
        return response.json();
    }
    
    async updateBook(id: number, data: any): Promise<any> {
        const book = await this.getBook(id);
        
        if (!book._links?.update) {
            throw new Error('Update nicht möglich');
        }
        
        const updateLink = book._links.update;
        const response = await fetch(updateLink.href, {
            method: updateLink.method,
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(data)
        });
        
        return response.json();
    }
    
    async deleteBook(id: number): Promise<void> {
        const book = await this.getBook(id);
        
        if (!book._links?.delete) {
            throw new Error('Delete nicht möglich');
        }
        
        const deleteLink = book._links.delete;
        await fetch(deleteLink.href, { method: deleteLink.method });
    }
    
    async getAuthorOfBook(bookId: number): Promise<any> {
        const book = await this.getBook(bookId);
        
        if (!book._links?.author) {
            throw new Error('Kein Autor zugewiesen');
        }
        
        const response = await fetch(book._links.author.href);
        return response.json();
    }
}

// Nutzung
const client = new HypermediaClient('http://localhost:3005');
const books = await client.getBooks(1);
const book = await client.getBook(1);
await client.updateBook(1, { price: 14.99 });
```

---

## Testen

### Mock-Server starten

```bash
cd /projekt-1-task-api/diverse/hypermedia-lab

# Alle 3 Sprachen starten
docker compose up -d

# ODER nur eine Sprache:
cd php && docker compose up -d
cd nodejs && docker compose up -d
cd csharp && docker compose up -d
```

### Ports

| Sprache | Port | URL |
|---------|------|-----|
| PHP | 3005 | http://localhost:3005 |
| Node.js | 3005 | http://localhost:3005 |
| C# | 3005 | http://localhost:3005 |

### curl Tests

```bash
# Buch mit HATEOAS-Links abrufen
curl http://localhost:3005/books/1

# Bücher mit Pagination-Links
curl "http://localhost:3005/books?page=1&limit=10"

# Buch mit eingebettetem Author
curl http://localhost:3005/books/1?embed=author
```

### Tests mit tests.http

Siehe `tests.http` für vollständige Test-Szenarien.

---

## Aufgaben

| Aufgabe | Erledigt |
|---------|----------|
| Buch mit _links abgerufen | [ ] |
| Pagination-Links getestet | [ ] |
| _embedded: author getestet | [ ] |
| Client mit Link-Following geschrieben | [ ] |

---

## Reflexionsfragen

1. Welche Vorteile bietet HATEOAS für die API-Entwicklung?
2. Warum sind standardisierte Link-Relations wichtig?
3. Wie beeinflusst HATEOAS die Payload-Größe?

---

## Siehe auch

- [OpenAPI Spec](openapi.yaml)
- [Tests](tests.http)
- [[API Mocking]]
- [[{xmpl rest hypermedia explanation]]
- [design-first-lab](../design-first-lab/)
