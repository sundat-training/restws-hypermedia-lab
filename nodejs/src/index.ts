/**
 * Hypermedia Bookstore API with HATEOAS
 * Node.js + Express
 * Port: 3000
 */

import express, { Request, Response } from 'express';

const app = express();
const PORT = 3000;
const BASE_URL = `http://localhost:3005`;

app.use(express.json());

// Seed data
const books = [
    { id: 1, title: 'Der Grüffelo', author_id: 1, price: 12.99 },
    { id: 2, title: 'Die kleine Raupe Nimmersatt', author_id: 2, price: 9.99 },
    { id: 3, title: 'Petermännchen', author_id: 1, price: 14.99 },
    { id: 4, title: 'Max und Moritz', author_id: 3, price: 7.99 },
    { id: 5, title: 'Der Struwwelpeter', author_id: 3, price: 8.99 },
];

const authors = [
    { id: 1, name: 'Julia Donaldson', birth_date: '1948-09-16' },
    { id: 2, name: 'Eric Carle', birth_date: '1929-06-25' },
    { id: 3, name: 'Wilhelm Busch', birth_date: '1832-01-15' },
];

function addBookLinks(book: any): any {
    const links: Record<string, any> = {
        self: { href: `${BASE_URL}/books/${book.id}` },
        collection: { href: `${BASE_URL}/books` },
        update: { href: `${BASE_URL}/books/${book.id}`, method: 'PUT' },
        delete: { href: `${BASE_URL}/books/${book.id}`, method: 'DELETE' }
    };
    
    if (book.author_id) {
        links['author'] = { href: `${BASE_URL}/authors/${book.author_id}` };
    }
    
    return { ...book, _links: links };
}

function addAuthorLinks(author: any): any {
    return {
        ...author,
        _links: {
            self: { href: `${BASE_URL}/authors/${author.id}` },
            collection: { href: `${BASE_URL}/authors` }
        }
    };
}

function addPaginationLinks(data: any[], page: number, limit: number, 
                           totalItems: number): any {
    const totalPages = Math.ceil(totalItems / limit);
    
    const links: Record<string, any> = {
        self: { href: `${BASE_URL}/books?page=${page}&limit=${limit}` },
        first: { href: `${BASE_URL}/books?page=1&limit=${limit}` },
        last: { href: `${BASE_URL}/books?page=${totalPages}&limit=${limit}` }
    };
    
    if (page > 1) {
        links['previous'] = { href: `${BASE_URL}/books?page=${page - 1}&limit=${limit}` };
    }
    
    if (page < totalPages) {
        links['next'] = { href: `${BASE_URL}/books?page=${page + 1}&limit=${limit}` };
    }
    
    return {
        data,
        meta: { page, limit, totalItems, totalPages },
        _links: links
    };
}

// GET /books
app.get('/books', (req: Request, res: Response) => {
    const page = parseInt(req.query.page as string) || 1;
    const limit = parseInt(req.query.limit as string) || 10;
    const embed = req.query.embed as string;
    
    let data = books.map(addBookLinks);
    
    if (embed === 'author') {
        data = data.map(book => {
            const author = authors.find(a => a.id === book.author_id);
            if (author) {
                book._embedded = { author: addAuthorLinks(author) };
            }
            return book;
        });
    }
    
    const totalItems = books.length;
    const offset = (page - 1) * limit;
    const pagedData = data.slice(offset, offset + limit);
    
    const response = addPaginationLinks(pagedData, page, limit, totalItems);
    res.json(response);
});

// GET /books/:id
app.get('/books/:id', (req: Request, res: Response) => {
    const id = parseInt(req.params.id);
    const embed = req.query.embed as string;
    
    const book = books.find(b => b.id === id);
    if (!book) {
        return res.status(404).json({ error: 'Not Found', message: 'Book not found' });
    }
    
    let response = addBookLinks(book);
    
    if (embed === 'author') {
        const author = authors.find(a => a.id === book.author_id);
        if (author) {
            response._embedded = { author: addAuthorLinks(author) };
        }
    }
    
    res.json(response);
});

// POST /books
app.post('/books', (req: Request, res: Response) => {
    const newBook = {
        id: Math.max(...books.map(b => b.id)) + 1,
        title: req.body.title || 'Unknown',
        author_id: req.body.author_id || 1,
        price: req.body.price || 0.00
    };
    
    books.push(newBook);
    res.status(201).location(`${BASE_URL}/books/${newBook.id}`).json(addBookLinks(newBook));
});

// PUT /books/:id
app.put('/books/:id', (req: Request, res: Response) => {
    const id = parseInt(req.params.id);
    const index = books.findIndex(b => b.id === id);
    
    if (index === -1) {
        return res.status(404).json({ error: 'Not Found' });
    }
    
    books[index] = { ...books[index], ...req.body };
    res.json(addBookLinks(books[index]));
});

// DELETE /books/:id
app.delete('/books/:id', (req: Request, res: Response) => {
    const id = parseInt(req.params.id);
    const index = books.findIndex(b => b.id === id);
    
    if (index === -1) {
        return res.status(404).json({ error: 'Not Found' });
    }
    
    books.splice(index, 1);
    res.status(204).send();
});

// GET /authors
app.get('/authors', (req: Request, res: Response) => {
    const data = authors.map(addAuthorLinks);
    res.json({ data, _links: { self: { href: `${BASE_URL}/authors` } } });
});

// GET /authors/:id
app.get('/authors/:id', (req: Request, res: Response) => {
    const id = parseInt(req.params.id);
    const author = authors.find(a => a.id === id);
    
    if (!author) {
        return res.status(404).json({ error: 'Not Found' });
    }
    
    const response = addAuthorLinks(author);
    response._embedded = { books: books.filter(b => b.author_id === id).map(addBookLinks) };
    
    res.json(response);
});

app.listen(PORT, '0.0.0.0', () => {
    console.log(`Hypermedia API running on port ${PORT}`);
});
