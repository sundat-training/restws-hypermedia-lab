<?php
/**
 * Hypermedia Bookstore API with HATEOAS
 * Port: 3000
 */

header('Content-Type: application/hal+json');
header('Access-Control-Allow-Origin: *');
header('Access-Control-Allow-Methods: GET, POST, PUT, DELETE, OPTIONS');

if ($_SERVER['REQUEST_METHOD'] === 'OPTIONS') {
    http_response_code(200);
    exit;
}

$baseUrl = "http://localhost:3005";
$method = $_SERVER['REQUEST_METHOD'];
$uri = parse_url($_SERVER['REQUEST_URI'], PHP_URL_PATH);
$input = json_decode(file_get_contents('php://input'), true) ?? [];

// Seed data
$books = [
    ['id' => 1, 'title' => 'Der Grüffelo', 'author_id' => 1, 'price' => 12.99],
    ['id' => 2, 'title' => 'Die kleine Raupe Nimmersatt', 'author_id' => 2, 'price' => 9.99],
    ['id' => 3, 'title' => 'Petermännchen', 'author_id' => 1, 'price' => 14.99],
    ['id' => 4, 'title' => 'Max und Moritz', 'author_id' => 3, 'price' => 7.99],
    ['id' => 5, 'title' => 'Der Struwwelpeter', 'author_id' => 3, 'price' => 8.99],
];

$authors = [
    ['id' => 1, 'name' => 'Julia Donaldson', 'birth_date' => '1948-09-16'],
    ['id' => 2, 'name' => 'Eric Carle', '1929-06-25'],
    ['id' => 3, 'name' => 'Wilhelm Busch', '1832-01-15'],
];

function addBookLinks(array $book, string $baseUrl): array {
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

function addAuthorLinks(array $author, string $baseUrl): array {
    $links = [
        'self' => ['href' => "{$baseUrl}/authors/{$author['id']}"],
        'collection' => ['href' => "{$baseUrl}/authors"]
    ];
    
    return array_merge($author, ['_links' => $links]);
}

function addEmbeddedAuthor(array $book, array $authors, string $baseUrl): array {
    $result = addBookLinks($book, $baseUrl);
    
    if (!empty($book['author_id'])) {
        $author = array_values(array_filter($authors, fn($a) => $a['id'] == $book['author_id']))[0] ?? null;
        if ($author) {
            $result['_embedded']['author'] = addAuthorLinks($author, $baseUrl);
        }
    }
    
    return $result;
}

function addPaginationLinks(array $books, int $page, int $limit, 
                           int $totalItems, string $baseUrl): array {
    $totalPages = (int)ceil($totalItems / $limit);
    
    $links = [
        'self' => ['href' => "{$baseUrl}/books?page={$page}&limit={$limit}"],
        'first' => ['href' => "{$baseUrl}/books?page=1&limit={$limit}"],
        'last' => ['href' => "{$baseUrl}/books?page={$totalPages}&limit={$limit}"]
    ];
    
    if ($page > 1) {
        $links['previous'] = ['href' => "{$baseUrl}/books?page=" . ($page - 1) . "&limit={$limit}"];
    }
    
    if ($page < $totalPages) {
        $links['next'] = ['href' => "{$baseUrl}/books?page=" . ($page + 1) . "&limit={$limit}"];
    }
    
    $data = array_map(fn($b) => addBookLinks($b, $baseUrl), $books);
    
    return [
        'data' => $data,
        'meta' => ['page' => $page, 'limit' => $limit, 'totalItems' => $totalItems, 'totalPages' => $totalPages],
        '_links' => $links
    ];
}

// Routing
if ($uri === '/books' && $method === 'GET') {
    $page = (int)($_GET['page'] ?? 1);
    $limit = (int)($_GET['limit'] ?? 10);
    $embed = $_GET['embed'] ?? null;
    
    $totalItems = count($books);
    $offset = ($page - 1) * $limit;
    $pagedBooks = array_slice($books, $offset, $limit);
    
    if ($embed === 'author') {
        $pagedBooks = array_map(fn($b) => addEmbeddedAuthor($b, $authors, $baseUrl), $pagedBooks);
    } else {
        $pagedBooks = array_map(fn($b) => addBookLinks($b, $baseUrl), $pagedBooks);
    }
    
    $response = addPaginationLinks($pagedBooks, $page, $limit, $totalItems, $baseUrl);
    echo json_encode($response, JSON_PRETTY_PRINT);
    
} elseif (preg_match('#^/books/(\d+)$#', $uri, $matches) && $method === 'GET') {
    $id = (int)$matches[1];
    $book = array_values(array_filter($books, fn($b) => $b['id'] == $id))[0] ?? null;
    
    if (!$book) {
        http_response_code(404);
        echo json_encode(['error' => 'Not Found', 'message' => 'Book not found']);
        exit;
    }
    
    $embed = $_GET['embed'] ?? null;
    
    if ($embed === 'author') {
        $response = addEmbeddedAuthor($book, $authors, $baseUrl);
    } else {
        $response = addBookLinks($book, $baseUrl);
    }
    
    echo json_encode($response, JSON_PRETTY_PRINT);
    
} elseif ($uri === '/books' && $method === 'POST') {
    $newId = max(array_column($books, 'id')) + 1;
    $newBook = [
        'id' => $newId,
        'title' => $input['title'] ?? 'Unknown',
        'author_id' => $input['author_id'] ?? 1,
        'price' => $input['price'] ?? 0.00
    ];
    $books[] = $newBook;
    
    http_response_code(201);
    header("Location: {$baseUrl}/books/{$newId}");
    echo json_encode(addBookLinks($newBook, $baseUrl), JSON_PRETTY_PRINT);
    
} elseif (preg_match('#^/books/(\d+)$#', $uri, $matches) && $method === 'PUT') {
    $id = (int)$matches[1];
    $index = array_search($id, array_column($books, 'id'));
    
    if ($index === false) {
        http_response_code(404);
        echo json_encode(['error' => 'Not Found']);
        exit;
    }
    
    $books[$index] = array_merge($books[$index], $input);
    echo json_encode(addBookLinks($books[$index], $baseUrl), JSON_PRETTY_PRINT);
    
} elseif (preg_match('#^/books/(\d+)$#', $uri, $matches) && $method === 'DELETE') {
    $id = (int)$matches[1];
    $index = array_search($id, array_column($books, 'id'));
    
    if ($index === false) {
        http_response_code(404);
        echo json_encode(['error' => 'Not Found']);
        exit;
    }
    
    array_splice($books, $index, 1);
    http_response_code(204);
    
} elseif ($uri === '/authors' && $method === 'GET') {
    $authorsWithLinks = array_map(fn($a) => addAuthorLinks($a, $baseUrl), $authors);
    echo json_encode(['data' => $authorsWithLinks, '_links' => ['self' => ['href' => "{$baseUrl}/authors"]]], JSON_PRETTY_PRINT);
    
} elseif (preg_match('#^/authors/(\d+)$#', $uri, $matches) && $method === 'GET') {
    $id = (int)$matches[1];
    $author = array_values(array_filter($authors, fn($a) => $a['id'] == $id))[0] ?? null;
    
    if (!$author) {
        http_response_code(404);
        echo json_encode(['error' => 'Not Found']);
        exit;
    }
    
    $response = addAuthorLinks($author, $baseUrl);
    $response['_embedded']['books'] = array_values(
        array_filter($books, fn($b) => $b['author_id'] == $id)
    );
    
    echo json_encode($response, JSON_PRETTY_PRINT);
    
} else {
    http_response_code(404);
    echo json_encode(['error' => 'Not Found', 'message' => 'Resource not found']);
}
