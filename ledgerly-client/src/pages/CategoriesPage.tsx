import { useEffect, useState, type FormEvent } from 'react';
import { useAppDispatch, useAppSelector } from '../app/hooks';
import { addCategory, fetchCategories, removeCategory, renameCategory } from '../features/categories/categoriesSlice';
import type { Category } from '../types';

export function CategoriesPage() {
  const dispatch = useAppDispatch();
  const { items, status, error } = useAppSelector((state) => state.categories);
  const [newName, setNewName] = useState('');
  const [editing, setEditing] = useState<Category | null>(null);
  const [editName, setEditName] = useState('');

  useEffect(() => {
    dispatch(fetchCategories());
  }, [dispatch]);

  async function handleAdd(e: FormEvent) {
    e.preventDefault();
    if (!newName.trim()) return;
    const result = await dispatch(addCategory(newName.trim()));
    if (addCategory.fulfilled.match(result)) {
      setNewName('');
    }
  }

  function startEdit(category: Category) {
    setEditing(category);
    setEditName(category.name);
  }

  async function handleRename(e: FormEvent) {
    e.preventDefault();
    if (!editing || !editName.trim()) return;
    const result = await dispatch(renameCategory({ id: editing.id, name: editName.trim() }));
    if (renameCategory.fulfilled.match(result)) {
      setEditing(null);
    }
  }

  async function handleDelete(category: Category) {
    if (!window.confirm(`Delete category "${category.name}"?`)) return;
    await dispatch(removeCategory(category.id));
  }

  return (
    <div className="page">
      <h1>Categories</h1>
      {error && <p className="form-error">{error}</p>}

      <form className="inline-form" onSubmit={handleAdd}>
        <input
          placeholder="New category name"
          value={newName}
          onChange={(e) => setNewName(e.target.value)}
        />
        <button type="submit">Add category</button>
      </form>

      {status === 'loading' && <p>Loading categories...</p>}

      <table className="data-table">
        <thead>
          <tr>
            <th>Name</th>
            <th>Type</th>
            <th></th>
          </tr>
        </thead>
        <tbody>
          {items.map((category) => (
            <tr key={category.id}>
              <td>
                {editing?.id === category.id ? (
                  <form className="inline-form" onSubmit={handleRename}>
                    <input value={editName} onChange={(e) => setEditName(e.target.value)} />
                    <button type="submit">Save</button>
                    <button type="button" onClick={() => setEditing(null)}>
                      Cancel
                    </button>
                  </form>
                ) : (
                  category.name
                )}
              </td>
              <td>{category.isDefault ? 'Default' : 'Custom'}</td>
              <td>
                {!category.isDefault && editing?.id !== category.id && (
                  <>
                    <button onClick={() => startEdit(category)}>Rename</button>
                    <button onClick={() => handleDelete(category)}>Delete</button>
                  </>
                )}
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}
