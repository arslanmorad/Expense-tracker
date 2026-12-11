import { useEffect, useRef, useState } from "react";
import { API_ENDPOINTS } from "../../../Configration/Urls";

export default function EditTransactionPopup({ categories, transaction, account, onClose }) {
    const dialogRef = useRef(null);
    const [Amount, setAmount] = useState(transaction.amount);
    const [type, setType] = useState(transaction.type);
    const [description, setDescription] = useState(transaction.description);
    const [categoryId, setCategoryId] = useState(transaction.categoryId || 0);
    const [subCategoryId, setSubCategoryId] = useState(transaction.subCategoryId || 0);
    const [loading, setLoading] = useState(false);
    const [error, setError] = useState(null);

    useEffect(() => {
        dialogRef.current.showModal();
    }, []);

    const filteredCategories = categories.filter((c) => c.type === type);
    const selectedCategory = filteredCategories.find((c) => c.id === categoryId);
    const availableSubCategories = selectedCategory?.subCategory || [];

    const handleEditTransaction = async (e) => {
        e.preventDefault();

        const token = localStorage.getItem("token");
        if (!token) {
            setLoading(false);
            setError("User must be logged in");
            return;
        }

        if (Amount <= 0 || !type || !description || !categoryId) {
            setError("Fill the missing requirements");
            return;
        }

        setError(null);

        const editTransaction = {
            Amount: Amount,
            Type: type,
            Description: description,
            CategoryId: categoryId,
            SubCategoryId: subCategoryId > 0 ? subCategoryId : null,
        };

        setLoading(true);

        try {
            const response = await fetch(API_ENDPOINTS.updateTransaction(transaction.id), {
                method: "PUT",
                headers: {
                    "Content-Type": "application/json",
                    "Authorization": "Bearer " + token,
                },
                body: JSON.stringify(editTransaction),
            });

            if (!response.ok) {
                setError("Failed to edit transaction");
                throw new Error("Failed to edit transaction");
            }

            await response.json();
            onClose();
        } catch (error) {
            setError("Error editing transaction");
        } finally {
            setLoading(false);
        }
    };

    return (
        <dialog className="transaction-dialog edit-transaction-dialog" ref={dialogRef}>
            <button type="button" className="create-close-btn" onClick={() => onClose()}>
                ✕
            </button>

            {error && <div className="create-acc-error">{error}</div>}

            <form onSubmit={handleEditTransaction}>
                <div className="form-row">
                    <div>
                        <label>Type</label>
                        <select
                            value={type}
                            onChange={(e) => {
                                setType(e.target.value);
                                setCategoryId(0);
                                setSubCategoryId(0);
                            }}
                        >
                            <option value="Income">Income</option>
                            <option value="Expense">Expense</option>
                        </select>
                    </div>

                    <div>
                        <label>Amount</label>
                        <input
                            autoFocus
                            type="number"
                            value={Amount}
                            onChange={(e) => setAmount(parseFloat(e.target.value) || 0)}
                        />
                    </div>
                </div>

                <label>Description</label>
                <input
                    type="text"
                    value={description}
                    onChange={(e) => setDescription(e.target.value)}
                />

                <label>Category</label>
                <select
                    value={categoryId}
                    onChange={(e) => {
                        setCategoryId(parseInt(e.target.value) || 0);
                        setSubCategoryId(0);
                    }}
                >
                    <option value={0}>Select a category</option>
                    {filteredCategories.map((category) => (
                        <option value={category.id} key={category.id}>
                            {`${category.name} ${category.icon}`}
                        </option>
                    ))}
                </select>

                {categoryId > 0 && availableSubCategories.length > 0 && (
                    <div>
                        <label>Sub-Category (Optional)</label>
                        <select
                            value={subCategoryId}
                            onChange={(e) => setSubCategoryId(parseInt(e.target.value) || 0)}
                        >
                            <option value={0}>None (Parent category only)</option>
                            {availableSubCategories.map((subCategory) => (
                                <option value={subCategory.id} key={subCategory.id}>
                                    {`${subCategory.name} ${subCategory.icon}`}
                                </option>
                            ))}
                        </select>
                    </div>
                )}

                <button className="edit-form-button" type="submit">
                    {loading ? "Editing..." : "Edit"}
                </button>
            </form>
        </dialog>
    );
}
