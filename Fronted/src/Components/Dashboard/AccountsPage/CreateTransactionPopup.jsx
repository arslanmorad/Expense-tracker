import { useEffect, useRef, useState } from "react";
import { API_ENDPOINTS } from "../../../Configration/Urls";
import "/src/Css/Dashboard/AccountPage/CreateTransactionPopup.css";

export default function CreateTransactionPopup({ accountId, onClose }) {
    const dialogRef = useRef(null);
    const [amount, setAmount] = useState(0);
    const [type, setType] = useState("Income");
    const [description, setDescription] = useState("");
    const [date, setDate] = useState(new Date().toISOString().split('T')[0]);
    const [categoryId, setCategoryId] = useState(0);
    const [categories, setCategories] = useState([]);
    const [subCategoryId, setSubCategoryId] = useState(0);
    const [loading, setLoading] = useState(false);
    const [error, setError] = useState(null);

    useEffect(() => {
        dialogRef.current.showModal();
        fetchAllCategories();
    }, []);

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

            setCategories([...incomeData, ...expenseData]);
        } catch (error) {
            setError(`Error fetching all categories: ${error.message}`);
        }
    };

    const filteredCategories = categories.filter((c) => c.type === type);
    const selectedCategory = filteredCategories.find((c) => c.id === categoryId);
    const availableSubCategories = selectedCategory?.subCategory || [];

    const handleCreateTransaction = async (e) => {
        e.preventDefault();

        const token = localStorage.getItem("token");
        if (!token) {
            setLoading(false);
            setError("User must be logged in");
            return;
        }

        if (!amount || !type || !description || !categoryId) {
            setError("Fill the missing requirements");
            return;
        }

        setError(null);

        const createTransaction = {
            AccountId: accountId,
            Amount: amount,
            Type: type,
            Description: description,
            CategoryId: categoryId,
            SubCategoryId: subCategoryId > 0 ? subCategoryId : null,
            Date: new Date(date).toISOString()
        };

        setLoading(true);

        try {
            const response = await fetch(API_ENDPOINTS.createTransaction, {
                method: "POST",
                headers: {
                    "Content-Type": "application/json",
                    "Authorization": "Bearer " + token
                },
                body: JSON.stringify(createTransaction)
            });

            if (!response.ok) {
                const errorTxt = await response.text();
                setError(errorTxt || "Failed to create transaction");
                throw new Error(errorTxt || "Failed to create transaction");
            }

            await response.json();
            onClose();
        } catch (error) {
            setError(error.message || "Error creating transaction");
        } finally {
            setLoading(false);
        }
    };

    return (
        <dialog className="transaction-dialog" ref={dialogRef}>
            <button type="button" className="transaction-close-button" onClick={() => onClose()}>✕</button>

            <form onSubmit={handleCreateTransaction}>
                {error && <div className="transaction-error">{error}</div>}

                <label className="amount">Amount</label>
                <input
                    autoFocus
                    className="amount-input"
                    type="number"
                    value={amount}
                    onChange={(e) => setAmount(parseFloat(e.target.value) || 0)}
                />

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
                    {loading ? "Creating..." : "Create"}
                </button>
            </form>
        </dialog>
    );
}