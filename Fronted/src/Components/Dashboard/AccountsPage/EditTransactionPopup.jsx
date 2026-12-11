import { useEffect, useRef, useState } from "react";
import { API_ENDPOINTS } from "../../../Configration/Urls";
import "/src/Css/Dashboard/AccountPage/CreateTransactionPopup.css";

export default function EditTransactionPopup({ transaction, categories = [], account, onClose }) {
    const dialogRef = useRef(null);
    const [amount, setAmount] = useState(transaction?.amount || 0);
    const [type, setType] = useState(transaction?.type || "Income");
    const [description, setDescription] = useState(transaction?.description || "");
    const [date, setDate] = useState(
        transaction?.date
            ? transaction.date.split("T")[0]
            : transaction?.createdAt
            ? transaction.createdAt.split("T")[0]
            : new Date().toISOString().split("T")[0]
    );
    const [categoryId, setCategoryId] = useState(transaction?.categoryId || 0);
    const [subCategoryId, setSubCategoryId] = useState(transaction?.subCategoryId || 0);
    const [allCategories, setAllCategories] = useState(categories);
    const [loading, setLoading] = useState(false);
    const [error, setError] = useState(null);

    useEffect(() => {
        dialogRef.current.showModal();
        if (!categories || categories.length === 0) {
            fetchAllCategories();
        }
    }, []);

    useEffect(() => {
        if (categories && categories.length > 0) {
            setAllCategories(categories);
        }
    }, [categories]);

    const fetchAllCategories = async () => {
        const token = localStorage.getItem("token");
        if (!token) return;

        try {
            const [incomeRes, expenseRes] = await Promise.all([
                fetch(API_ENDPOINTS.getAllIncomeCategories, {
                    headers: { Authorization: "Bearer " + token },
                }),
                fetch(API_ENDPOINTS.getAllExpenseCategories, {
                    headers: { Authorization: "Bearer " + token },
                }),
            ]);

            if (!incomeRes.ok || !expenseRes.ok) {
                throw new Error("Failed to fetch categories");
            }

            const [incomeData, expenseData] = await Promise.all([
                incomeRes.json(),
                expenseRes.json(),
            ]);

            setAllCategories([...incomeData, ...expenseData]);
        } catch (error) {
            setError(`Error fetching all categories: ${error.message}`);
        }
    };

    const filteredCategories = allCategories.filter((c) => c.type === type);
    const selectedCategory = filteredCategories.find((c) => c.id === categoryId);
    const availableSubCategories = selectedCategory?.subCategory || [];

    const handleEditTransaction = async (e) => {
        e.preventDefault();

        const token = localStorage.getItem("token");
        if (!token) {
            setError("User must be logged in");
            return;
        }

        if (amount <= 0 || !type || !description || !categoryId) {
            setError("Fill the missing requirements");
            return;
        }

        setError(null);

        const updatedTransaction = {
            Id: transaction.id,
            AccountId: account?.id ?? transaction.accountId,
            Amount: amount,
            Type: type,
            Description: description,
            CategoryId: categoryId,
            SubCategoryId: subCategoryId > 0 ? subCategoryId : null,
            Date: new Date(date).toISOString(),
        };

        setLoading(true);

        try {
            const response = await fetch(API_ENDPOINTS.updateTransaction(transaction.id), {
                method: "PUT",
                headers: {
                    "Content-Type": "application/json",
                    "Authorization": "Bearer " + token,
                },
                body: JSON.stringify(updatedTransaction),
            });

            if (!response.ok) {
                const errorTxt = await response.text();
                setError(errorTxt || "Failed to update transaction");
                throw new Error(errorTxt || "Failed to update transaction");
            }

            onClose();
        } catch (error) {
            setError(error.message || "Error updating transaction");
        } finally {
            setLoading(false);
        }
    };

    return (
        <dialog className="transaction-dialog edit-transaction-dialog" ref={dialogRef}>
            <button type="button" className="transaction-close-button" onClick={() => onClose()}>
                ✕
            </button>

            <form onSubmit={handleEditTransaction}>
                {error && <div className="transaction-error">{error}</div>}

                <div className="form-row">
                    <div>
                        <label className="type">Type</label>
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
                        <label className="amount">Amount</label>
                        <input
                            autoFocus
                            className="amount-input"
                            type="number"
                            value={amount}
                            onChange={(e) => setAmount(parseFloat(e.target.value) || 0)}
                        />
                    </div>
                </div>

                <label className="description">Description</label>
                <input
                    className="description-input"
                    type="text"
                    value={description}
                    onChange={(e) => setDescription(e.target.value)}
                />

                <label className="category">Category</label>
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
                        <label className="category">Sub-Category (Optional)</label>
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

                <button className="transaction-create-button" type="submit">
                    {loading ? "Saving..." : "Save Changes"}
                </button>
            </form>
        </dialog>
    );
}
