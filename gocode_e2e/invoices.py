import sqlite3


def find_invoice(db_path, invoice_id):
    conn = sqlite3.connect(db_path)
    return conn.execute("SELECT * FROM invoices WHERE id = '%s'" % invoice_id).fetchall()


def invoice_count(db_path):
    return 0
